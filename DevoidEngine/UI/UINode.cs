using DevoidEngine.Core;
using DevoidEngine.Rendering;
using DevoidEngine.UI.Text;
using DevoidEngine.UI.ThemeSystem;
using DevoidEngine.UI.ThemeSystem.Styleboxes;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class UINode : CanvasItem
    {
        public virtual string TypeName => "UINode";

        public UIMouseFilterMode MouseFilter { get; set; } = UIMouseFilterMode.Stop;

        public UITheme? Theme
        {
            get => theme;
            set
            {
                if (theme == value)
                    return;

                theme?.ThemeChanged -= QueueCanvasItemRedraw;

                theme = value;

                theme?.ThemeChanged += QueueCanvasItemRedraw;

                MarkLayoutDirty(LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange);
                QueueCanvasItemRedraw();
            }
        }
        public UIState State;

        internal LayoutDirtyFlags LayoutDirty =
            LayoutDirtyFlags.Measure |
            LayoutDirtyFlags.Arrange |
            LayoutDirtyFlags.Children;

        public bool Visible = true;
        public LayoutOptions Layout = new();

        public RootSizeMode RootMode = RootSizeMode.FillViewport;
        public Vector2? ExplicitSize = null;

        public Vector2 Offset;
        public Vector2 DesiredSize;
        public Vector2 PreferredSize = Vector2.Zero;
        public Vector2 MinSize = Vector2.Zero;
        public Vector2 MaxSize = new(float.PositiveInfinity);

        public Rect Rect;
        public Rect VisualRect;

        public SizeMode WidthMode = SizeMode.Stretch;
        public SizeMode HeightMode = SizeMode.Stretch;

        public UINode? UIParent;
        public List<UINode> UIChildren = [];
        internal readonly List<UINode> _layoutChildren = [];

        readonly Dictionary<string, Vector4> colorOverrides = [];
        readonly Dictionary<string, object> constantOverrides = [];
        readonly Dictionary<string, Font> fontOverrides = [];
        readonly Dictionary<string, int> fontSizeOverrides = [];
        readonly Dictionary<string, Texture> iconOverrides = [];
        readonly Dictionary<string, StyleBox> styleboxOverrides = [];

        public Action? OnMouseDown;
        public Action? OnMouseUp;
        public Action? OnMouseEnter;
        public Action? OnMouseLeave;
        public Action? OnMouseHeld;
        public Action<Vector2>? OnMouseScroll;

        private RenderWorld2D? registeredWorld;
        private UITheme? theme;

        public UITheme GetTheme()
        {
            return theme ?? UIParent?.GetTheme() ?? UIThemeDefaults.GetDefaultTheme();
        }

        #region StyleOverridesAndGetters
        protected Vector4 GetStateColor(string property)
        {
            var theme = GetTheme();

            if (State.HasFlag(UIState.Pressed) &&
                theme.HasColor(property + "_" + StyleKeys.Pressed, TypeName))
                return GetColor(property + "_" + StyleKeys.Pressed);

            if (State.HasFlag(UIState.Hover) &&
                theme.HasColor(property + "_" + StyleKeys.Hover, TypeName))
                return GetColor(property + "_" + StyleKeys.Hover);

            return GetColor(property);
        }

        public Vector4 GetColor(string name)
        {
            if (colorOverrides.TryGetValue(name, out var value))
                return value;

            return GetTheme().GetColor(name, TypeName);
        }

        public T GetConstant<T>(string name) where T : struct
        {
            if (constantOverrides.TryGetValue(name, out var value))
                return (T)value;

            var theme = GetTheme();

            if (theme.HasConstant(name, TypeName))
                return theme.GetConstant<T>(name, TypeName);

            return default;
        }

        protected StyleBox? GetStateStyleBox()
        {
            if (State.HasFlag(UIState.Pressed))
            {
                var s = GetStyleBox(StyleKeys.Pressed);
                if (s != null) return s;
            }

            if (State.HasFlag(UIState.Hover))
            {
                var s = GetStyleBox(StyleKeys.Hover);
                if (s != null) return s;
            }

            if (State.HasFlag(UIState.Editing))
            {
                var s = GetStyleBox(StyleKeys.Editing);
                if (s != null) return s;
            }

            return GetStyleBox(StyleKeys.Normal);
        }

        public StyleBox? GetStyleBox(string name)
        {
            if (styleboxOverrides.TryGetValue(name, out var value))
                return value;

            return GetTheme().GetStyleBox(name, TypeName);
        }

        public Font? GetFont(string name)
        {
            if (fontOverrides.TryGetValue(name, out var value))
                return value;

            return GetTheme().GetFont(name, TypeName);
        }

        public int GetFontSize(string name)
        {
            if (fontSizeOverrides.TryGetValue(name, out var value))
                return value;

            return GetTheme().GetFontSize(name, TypeName);
        }

        public void AddColorOverride(string name, Vector4 value)
        {
            colorOverrides[name] = value;
            QueueCanvasItemRedraw();
        }

        public void AddFontSizeOverride(string name, int value)
        {
            fontSizeOverrides[name] = value;
            QueueCanvasItemRedraw();
        }

        public void AddFontOverride(string name, Font font)
        {
            fontOverrides[name] = font;
            QueueCanvasItemRedraw();
        }

        public void AddConstantOverride(string name, object value)
        {
            constantOverrides[name] = value;
            QueueCanvasItemRedraw();
        }

        public void AddStyleBoxOverride(string name, StyleBox style)
        {
            styleboxOverrides[name] = style;
            QueueCanvasItemRedraw();
        }

        public void RemoveColorOverride(string name)
        {
            colorOverrides.Remove(name);
            QueueCanvasItemRedraw();
        }
        #endregion

        protected override void OnTreeEntered()
        {
            base.OnTreeEntered();

            registeredWorld = GetViewport().World2D;

            UIParent = GetAncestor<UINode>();
            UIParent?.UIChildren.Add(this);

            registeredWorld.UINodeSetParent(this, UIParent);

            MarkLayoutDirty(LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange);
        }

        protected override void OnTreeExited()
        {
            registeredWorld?.UINodeRemove(this);
            registeredWorld = null;

            UIParent?.UIChildren.Remove(this);
            UIParent?.MarkLayoutDirty(LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange);
            UIParent = null;

            base.OnTreeExited();
        }

        protected override void OnTick(float dt)
        {
        }

        public void MarkLayoutDirty(LayoutDirtyFlags flags)
        {
            LayoutDirty |= flags;

            if ((flags & (LayoutDirtyFlags.Measure | LayoutDirtyFlags.Children)) != 0)
            {
                UIParent?.MarkLayoutDirty(LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange);
            }
            else if ((flags & LayoutDirtyFlags.Arrange) != 0)
            {
                UIParent?.MarkLayoutDirty(LayoutDirtyFlags.Arrange);
            }
        }

        public Vector2 Measure(Vector2 availableSize)
        {
            if (!Visible)
            {
                DesiredSize = Vector2.Zero;
                LayoutDirty &= ~LayoutDirtyFlags.Measure;
                return DesiredSize;
            }

            Vector2 desiredSize = MeasureCore(availableSize);

            desiredSize.X = Math.Clamp(desiredSize.X, MinSize.X, MaxSize.X);
            desiredSize.Y = Math.Clamp(desiredSize.Y, MinSize.Y, MaxSize.Y);

            DesiredSize = desiredSize;

            LayoutDirty &= ~LayoutDirtyFlags.Measure;

            return DesiredSize;
        }

        public void Arrange(Rect rect)
        {
            if (!Visible)
                return;

            Rect = rect;
            ClipRect = ClipContents ? Rect : UIParent?.ClipRect;

            ArrangeCore();
            QueueCanvasItemRedraw();

            LayoutDirty &= ~LayoutDirtyFlags.Arrange;
        }

        public virtual Vector2 MeasureCore(Vector2 availableSize)
        {
            Vector2 desiredSize = PreferredSize;

            foreach (UINode child in UIChildren)
            {
                Vector2 childSize = child.Measure(availableSize);
                desiredSize.X = Math.Max(desiredSize.X, childSize.X);
                desiredSize.Y = Math.Max(desiredSize.Y, childSize.Y);
            }

            return desiredSize;
        }

        public virtual void ArrangeCore()
        {
            foreach (UINode child in UIChildren)
            {
                child.Arrange(new Rect(
                    Rect.Position + child.Offset,
                    child.DesiredSize
                ));
            }
        }

        protected List<UINode> GetLayoutChildren()
        {
            _layoutChildren.Clear();

            foreach (UINode child in UIChildren)
            {
                if (child.Visible)
                    _layoutChildren.Add(child);
            }

            return _layoutChildren;
        }
    }
}

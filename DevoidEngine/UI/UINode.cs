using DevoidEngine.Core;
using DevoidEngine.InputSystem;
using DevoidEngine.InputSystem.InputDevices;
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

        public UIMouseFilterMode MouseFilter { get; set; } = UIMouseFilterMode.Pass;
        public bool Focusable { get; set; } = false;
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

        internal LayoutDirtyFlags LayoutDirty = LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange | LayoutDirtyFlags.Children;
        public LayoutOptions Layout = new();
        public RootSizeMode RootMode = RootSizeMode.FillViewport;
        #region RENDERING_TRANSFORMS

        private Vector2 positionOffset;
        public Vector2 PositionOffset
        {
            get => positionOffset;
            set
            {
                if (positionOffset == value) return;
                positionOffset = value;
                UpdateTransform();
            }
        }

        private Vector2 scale = Vector2.One;
        public Vector2 Scale
        {
            get => scale;
            set
            {
                if (scale == value) return;
                scale = value;
                UpdateTransform();
            }
        }

        private float rotation;
        public float Rotation
        {
            get => rotation;
            set
            {
                if (rotation == value) return;
                rotation = value;
                UpdateTransform();
            }
        }

        private Vector2 pivotOffset;
        public Vector2 PivotOffset
        {
            get => pivotOffset;
            set
            {
                if (pivotOffset == value) return;
                pivotOffset = value;
                UpdateTransform();
            }
        }

        private Matrix4x4 localTransform = Matrix4x4.Identity;
        private Matrix4x4 globalTransform = Matrix4x4.Identity;
        private Matrix4x4 inverseGlobalTransform = Matrix4x4.Identity;
        private bool globalTransformInvertible = true;
        private bool transformDirty = true;

        public Matrix4x4 LocalTransform
        {
            get
            {
                if (transformDirty)
                    RecalculateTransform();

                return localTransform;
            }
        }

        public Matrix4x4 GlobalTransform
        {
            get
            {
                if (transformDirty)
                    RecalculateTransform();

                return globalTransform;
            }
        }

        private void UpdateTransform()
        {
            transformDirty = true;
            SetRenderingTransform(GlobalTransform);

            foreach (UINode child in UIChildren)
                child.MarkGlobalTransformDirty();
        }

        private void MarkGlobalTransformDirty()
        {
            transformDirty = true;
            SetRenderingTransform(GlobalTransform);

            foreach (UINode child in UIChildren)
                child.MarkGlobalTransformDirty();
        }

        private void RecalculateTransform()
        {
            Vector2 pivot = Rect.Position + Rect.Size * PivotOffset;

            localTransform =
                Matrix4x4.CreateTranslation(-pivot.X, -pivot.Y, 0f) *
                Matrix4x4.CreateScale(Scale.X, Scale.Y, 1f) *
                Matrix4x4.CreateRotationZ(Rotation) *
                Matrix4x4.CreateTranslation(pivot.X + PositionOffset.X, pivot.Y + PositionOffset.Y, 0f);

            globalTransform = UIParent != null
                ? localTransform * UIParent.GlobalTransform
                : localTransform;

            globalTransformInvertible = Matrix4x4.Invert(globalTransform, out inverseGlobalTransform);
            transformDirty = false;
        }

        public bool ContainsPoint(Vector2 viewportPosition)
        {
            if (transformDirty)
                RecalculateTransform();

            if (!globalTransformInvertible)
                return false;

            Vector3 localPosition = Vector3.Transform(
                new Vector3(viewportPosition, 0f),
                inverseGlobalTransform
            );

            return RectContains(Rect, new Vector2(localPosition.X, localPosition.Y));
        }

        #endregion


        public Vector2? ExplicitSize = null;

        public Vector2 Offset;
        public Vector2 DesiredSize;
        public Vector2 PreferredSize = Vector2.Zero;
        public Vector2 MinSize = Vector2.Zero;
        public Vector2 MaxSize = new(float.PositiveInfinity);

        public Rect Rect;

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
        protected void AddInternalUIChild(UINode child)
        {
            if (child.UIParent == this)
                return;

            child.UIParent?.RemoveInternalUIChild(child);

            child.UIParent = this;
            UIChildren.Add(child);
            child.SetCanvasItemParent(this);
            registeredWorld?.UINodeSetParent(child, this);
        }

        protected void RemoveInternalUIChild(UINode child)
        {
            if (!UIChildren.Remove(child))
                return;
            child.SetCanvasItemParent(null);
            registeredWorld?.UINodeRemove(child);
            child.UIParent = null;
        }

        public Vector2 GlobalMousePosition => UIParent?.GlobalMousePosition ?? GetViewport().MousePosition;

        public Vector2 LocalMousePosition => GetLocalMousePosition(GlobalMousePosition);

        public Vector2 GetLocalMousePosition(Vector2 viewportPosition)
        {
            if (transformDirty)
                RecalculateTransform();

            if (!globalTransformInvertible)
                return Vector2.Zero;

            Vector3 local = Vector3.Transform(new Vector3(viewportPosition, 0f), inverseGlobalTransform);
            return new Vector2(local.X, local.Y);
        }
        internal bool DispatchUIInput(ref InputEvent e)
        {
            if (!Visible)
                return false;

            for (int i = UIChildren.Count - 1; i >= 0; i--)
            {
                if (UIChildren[i].DispatchUIInput(ref e))
                    return true;
            }

            OnUIInput(ref e);

            return e.Consumed;
        }
        internal UIMouseDispatchResult DispatchMouseInput(ref InputEvent e, Vector2 mousePosition)
        {
            if (!Visible)
                return UIMouseDispatchResult.Ignored;

            bool isScrollEvent =
                e.EventType == InputEventType.Axis &&
                e.ControlKind == ControlKind.Delta &&
                (e.Control == (ushort)MouseAxis.ScrollX ||
                 e.Control == (ushort)MouseAxis.ScrollY);

            if (ClipContents && !ContainsPoint(mousePosition))
                return UIMouseDispatchResult.Ignored;

            for (int i = UIChildren.Count - 1; i >= 0; i--)
            {
                UIMouseDispatchResult result = UIChildren[i].DispatchMouseInput(ref e, mousePosition);

                if (e.Consumed)
                    return UIMouseDispatchResult.Stopped;

                if (result == UIMouseDispatchResult.Stopped)
                {
                    if (!isScrollEvent)
                        return UIMouseDispatchResult.Stopped;

                    break;
                }

                if (result == UIMouseDispatchResult.Passed)
                    break;
            }

            if (!ContainsPoint(mousePosition))
                return UIMouseDispatchResult.Ignored;

            if (MouseFilter == UIMouseFilterMode.Ignore)
                return UIMouseDispatchResult.Ignored;

            HandleMouseEvent(ref e, mousePosition);

            if (e.Consumed)
                return UIMouseDispatchResult.Stopped;

            return MouseFilter == UIMouseFilterMode.Stop && !isScrollEvent
                ? UIMouseDispatchResult.Stopped
                : UIMouseDispatchResult.Passed;
        }
        internal UIMouseDispatchResult DispatchMouseDrag(ref InputEvent e, Vector2 mousePosition)
        {
            for (UINode? node = this; node != null; node = node.UIParent)
            {
                if (!node.Visible)
                    return UIMouseDispatchResult.Ignored;

                if (node.MouseFilter == UIMouseFilterMode.Ignore)
                    continue;

                node.OnMouseDragEvent(ref e, mousePosition);

                if (e.Consumed || node.MouseFilter == UIMouseFilterMode.Stop)
                    return UIMouseDispatchResult.Stopped;
            }

            return UIMouseDispatchResult.Passed;
        }
        internal UIMouseDispatchResult DispatchMouseUp(ref InputEvent e)
        {
            for (UINode? node = this; node != null; node = node.UIParent)
            {
                if (!node.Visible)
                    return UIMouseDispatchResult.Ignored;

                if (node.MouseFilter == UIMouseFilterMode.Ignore)
                    continue;

                node.OnMouseUpEvent(ref e);

                if (!e.Consumed)
                    node.OnMouseUp?.Invoke();

                if (e.Consumed || node.MouseFilter == UIMouseFilterMode.Stop)
                    return UIMouseDispatchResult.Stopped;
            }

            return UIMouseDispatchResult.Passed;
        }
        private void HandleMouseEvent(ref InputEvent e, Vector2 mousePosition)
        {

            if (e.DeviceType != InputDeviceType.Mouse)
                return;


            switch (e.EventType)
            {
                case InputEventType.Button:
                    {
                        if (e.ControlType != InputValueType.Bool)
                            return;


                        if (e.Value != 0f)
                        {
                            OnMouseDownEvent(ref e, mousePosition);
                            if (!e.Consumed)
                                OnMouseDown?.Invoke();
                        }
                        else
                        {
                            OnMouseUpEvent(ref e);
                            if (!e.Consumed)
                                OnMouseUp?.Invoke();
                        }

                        break;
                    }

                case InputEventType.Axis:
                    {
                        if (e.ControlKind != ControlKind.Delta)
                            return;

                        if (e.Control == (ushort)MouseAxis.ScrollX || e.Control == (ushort)MouseAxis.ScrollY)
                        {
                            OnMouseScrollEvent(ref e);
                            if (!e.Consumed)
                                OnMouseScroll?.Invoke(new Vector2(e.Value, 0));
                        }
                        else
                        {
                            OnMouseMotionEvent(ref e, mousePosition);
                        }

                        break;
                    }
            }
        }
        public virtual void OnUIInput(ref InputEvent e) { }
        public virtual void OnMouseMotionEvent(ref InputEvent e, Vector2 mousePosition) { }
        public virtual void OnMouseDownEvent(ref InputEvent e, Vector2 mousePosition) { }
        public virtual void OnMouseUpEvent(ref InputEvent e) { }
        public virtual void OnMouseEnterEvent(ref InputEvent e) { }
        public virtual void OnMouseLeaveEvent(ref InputEvent e) { }
        public virtual void OnMouseHeldEvent(ref InputEvent e) { }
        public virtual void OnMouseScrollEvent(ref InputEvent e) { }
        public virtual void OnMouseDragEvent(ref InputEvent e, Vector2 mousePosition) { }
        public virtual void OnStateChanged() { }
        public virtual void OnFocusEntered() { }
        public virtual void OnFocusExited() { }

        public void GrabFocus()
        {
            GetViewport().World2D.SetFocus(this);
        }

        public void ReleaseFocus()
        {
            if (GetViewport().World2D.FocusedNode == this)
                GetViewport().World2D.ClearFocus();
        }
        private static bool RectContains(Rect rect, Vector2 point)
        {
            return point.X >= rect.Position.X &&
                   point.Y >= rect.Position.Y &&
                   point.X < rect.Position.X + rect.Size.X &&
                   point.Y < rect.Position.Y + rect.Size.Y;
        }


        #region StyleOverridesAndGetters
        internal void SetState(UIState state, bool enabled)
        {
            UIState newState = enabled ? State | state : State & ~state;

            if (State == newState)
                return;

            State = newState;
            QueueCanvasItemRedraw();
            OnStateChanged();
        }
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
            if ((State & UIState.Disabled) != 0)
            {
                var s = GetStyleBox(StyleKeys.Disabled);
                if (s != null) return s;
            }

            if ((State & UIState.Active) != 0)
            {
                var s = GetStyleBox(StyleKeys.Active);
                if (s != null) return s;
            }

            if ((State & UIState.Focused) != 0)
            {
                var s = GetStyleBox(StyleKeys.Focused);
                if (s != null) return s;
            }

            if ((State & UIState.Pressed) != 0)
            {
                var s = GetStyleBox(StyleKeys.Pressed);
                if (s != null) return s;
            }

            if ((State & UIState.Hover) != 0)
            {
                var s = GetStyleBox(StyleKeys.Hover);
                if (s != null) return s;
            }

            if ((State & UIState.Editing) != 0)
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
            SetCanvasItemParent(UIParent);
            UIParent?.UIChildren.Add(this);

            registeredWorld.UINodeSetParent(this, UIParent);

            MarkLayoutDirty(LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange);
        }

        protected override void OnTreeExited()
        {
            if (registeredWorld?.FocusedNode == this)
                registeredWorld.ClearFocus();

            registeredWorld?.UINodeRemove(this);
            registeredWorld = null;

            UIParent?.UIChildren.Remove(this);
            UIParent?.MarkLayoutDirty(LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange);
            UIParent = null;
            SetCanvasItemParent(UIParent);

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
                LayoutDirty |= LayoutDirtyFlags.Arrange;
                UIParent?.MarkChildMeasureDirty();
            }
            else if ((flags & LayoutDirtyFlags.Arrange) != 0)
            {
                UIParent?.MarkLayoutDirty(LayoutDirtyFlags.Arrange);
            }
        }

        private void MarkMeasureDirty()
        {
            if ((LayoutDirty & LayoutDirtyFlags.Measure) != 0)
                return;

            LayoutDirty |= LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange;
            UIParent?.MarkChildMeasureDirty();
        }

        private void MarkChildMeasureDirty()
        {
            if ((LayoutDirty & LayoutDirtyFlags.Measure) != 0)
                return;

            LayoutDirty |= LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange;
            UIParent?.MarkChildMeasureDirty();
        }

        public Vector2 Measure(Vector2 availableSize)
        {
            if (!Visible)
            {
                DesiredSize = Vector2.Zero;
                LayoutDirty &= ~LayoutDirtyFlags.Measure;
                return DesiredSize;
            }

            Vector2 previousSize = DesiredSize;

            Vector2 desiredSize = MeasureCore(availableSize);

            desiredSize.X = Math.Clamp(desiredSize.X, MinSize.X, MaxSize.X);
            desiredSize.Y = Math.Clamp(desiredSize.Y, MinSize.Y, MaxSize.Y);

            DesiredSize = desiredSize;
            LayoutDirty &= ~LayoutDirtyFlags.Measure;

            if (previousSize != desiredSize)
                UIParent?.MarkChildMeasureDirty();

            return DesiredSize;
        }
        public void Arrange(Rect rect)
        {
            if (!Visible)
                return;

            bool rectChanged = Rect.Position != rect.Position || Rect.Size != rect.Size;

            if (rectChanged)
            {
                Rect = rect;
                UpdateTransform();
                QueueCanvasItemRedraw();
            }

            ClipRect = ClipContents ? Rect : UIParent?.ClipRect;

            ArrangeCore();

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
        protected override void OnDestroy()
        {
            for (int i = UIChildren.Count - 1; i >= 0; i--)
            {
                UIChildren[i].OnDestroy();
            }
            UIChildren.Clear();
            UIParent = null;
            DestroyCanvasItem();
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

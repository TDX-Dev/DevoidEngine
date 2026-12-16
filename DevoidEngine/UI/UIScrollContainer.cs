
using DevoidEngine.InputSystem;
using DevoidEngine.InputSystem.InputDevices;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class UIScrollContainer : UINode
    {
        public override string TypeName => "UIScrollContainer";

        public bool ScrollVertical = true;
        public bool ScrollHorizontal = false;
        public float WheelSpeed = 40f;
        public float ScrollBarThickness = 12f;

        private readonly UIScrollBar VerticalScrollBar;
        private readonly UIScrollBar HorizontalScrollBar;

        private UINode? content;
        private Vector2 scrollOffset;
        private Vector2 viewportSize;

        public Vector2 ScrollOffset
        {
            get => scrollOffset;
            set => SetScrollOffset(value);
        }

        public Vector2 MaxScroll
        {
            get
            {
                if (content == null)
                    return Vector2.Zero;

                return Vector2.Max(
                    Vector2.Zero,
                    content.Rect.Size - viewportSize
                );
            }
        }

        public UIScrollContainer()
        {
            ClipContents = true;
            MouseFilter = UIMouseFilterMode.Stop;

            VerticalScrollBar = new UIScrollBar
            {
                Orientation = UIScrollBarOrientation.Vertical,
                Visible = false
            };

            HorizontalScrollBar = new UIScrollBar
            {
                Orientation = UIScrollBarOrientation.Horizontal,
                Visible = false
            };

            VerticalScrollBar.ValueChanged += value =>
                SetScrollOffset(new Vector2(scrollOffset.X, value));

            HorizontalScrollBar.ValueChanged += value =>
                SetScrollOffset(new Vector2(value, scrollOffset.Y));

            AddInternalUIChild(VerticalScrollBar);
            AddInternalUIChild(HorizontalScrollBar);
        }

        private UINode? GetContent()
        {
            foreach (UINode child in UIChildren)
            {
                if (child != VerticalScrollBar && child != HorizontalScrollBar && child.Visible)
                {
                    return child;
                }
            }

            return null;
        }

        public override Vector2 MeasureCore(Vector2 availableSize)
        {
            content = GetContent();

            if (content == null)
                return PreferredSize;

            Vector2 contentAvailable = availableSize;

            if (ScrollVertical)
                contentAvailable.Y = float.PositiveInfinity;

            if (ScrollHorizontal)
                contentAvailable.X = float.PositiveInfinity;

            content.Measure(contentAvailable);

            return PreferredSize;
        }


        public override void ArrangeCore()
        {
            content = GetContent();

            if (content == null)
            {
                VerticalScrollBar.Visible = false;
                HorizontalScrollBar.Visible = false;
                scrollOffset = Vector2.Zero;
                viewportSize = Rect.Size;
                return;
            }

            Vector2 containerSize = Rect.Size;
            Vector2 contentSize = content.DesiredSize;

            // Determine the initial content dimensions.
            if (!ScrollHorizontal)
                contentSize.X = containerSize.X;

            if (!ScrollVertical)
                contentSize.Y = containerSize.Y;

            contentSize = Vector2.Max(contentSize, containerSize);

            // Determine scrollbar visibility.
            bool showVertical = false;
            bool showHorizontal = false;

            // Iterate to account for one scrollbar causing the other to appear.
            for (int i = 0; i < 2; i++)
            {
                Vector2 availableSize = containerSize;

                if (showVertical)
                    availableSize.X -= ScrollBarThickness;

                if (showHorizontal)
                    availableSize.Y -= ScrollBarThickness;

                showVertical = ScrollVertical && contentSize.Y > availableSize.Y;
                showHorizontal = ScrollHorizontal && contentSize.X > availableSize.X;
            }

            // Calculate the actual content viewport.
            viewportSize = containerSize;

            if (showVertical)
                viewportSize.X -= ScrollBarThickness;

            if (showHorizontal)
                viewportSize.Y -= ScrollBarThickness;

            // Constrain non-scrolling axes to the actual viewport.
            if (!ScrollHorizontal)
                contentSize.X = viewportSize.X;

            if (!ScrollVertical)
                contentSize.Y = viewportSize.Y;

            contentSize = Vector2.Max(contentSize, viewportSize);

            // Arrange content.
            content.Arrange(new Rect(Rect.Position, contentSize));

            // Update scrollbar visibility.
            VerticalScrollBar.Visible = showVertical;
            HorizontalScrollBar.Visible = showHorizontal;

            // Arrange vertical scrollbar.
            if (showVertical)
            {
                VerticalScrollBar.Arrange(new Rect(
                    new Vector2(
                        Rect.Position.X + containerSize.X - ScrollBarThickness,
                        Rect.Position.Y
                    ),
                    new Vector2(
                        ScrollBarThickness,
                        viewportSize.Y
                    )
                ));
            }

            // Arrange horizontal scrollbar.
            if (showHorizontal)
            {
                HorizontalScrollBar.Arrange(new Rect(
                    new Vector2(
                        Rect.Position.X,
                        Rect.Position.Y + containerSize.Y - ScrollBarThickness
                    ),
                    new Vector2(
                        viewportSize.X,
                        ScrollBarThickness
                    )
                ));
            }

            // Synchronize scrollbar values.
            VerticalScrollBar.SetScroll(
                scrollOffset.Y,
                contentSize.Y,
                viewportSize.Y
            );

            HorizontalScrollBar.SetScroll(
                scrollOffset.X,
                contentSize.X,
                viewportSize.X
            );

            SetScrollOffset(scrollOffset);
        }


        public void SetScrollOffset(Vector2 value)
        {
            Vector2 maxScroll = MaxScroll;

            scrollOffset = new Vector2(
                ScrollHorizontal
                    ? Math.Clamp(value.X, 0f, maxScroll.X)
                    : 0f,

                ScrollVertical
                    ? Math.Clamp(value.Y, 0f, maxScroll.Y)
                    : 0f
            );

            content?.PositionOffset = -scrollOffset;

            VerticalScrollBar.SetScroll(
                scrollOffset.Y,
                content?.Rect.Size.Y ?? 0f,
                viewportSize.Y
            );

            HorizontalScrollBar.SetScroll(
                scrollOffset.X,
                content?.Rect.Size.X ?? 0f,
                viewportSize.X
            );
        }

        public override void OnMouseScrollEvent(ref InputEvent e)
        {
            if (e.Control == (ushort)MouseAxis.ScrollY && ScrollVertical)
            {
                SetScrollOffset(
                    scrollOffset + new Vector2(0f, -e.Value * WheelSpeed)
                );

                e.Consumed = true;
            }
            else if (e.Control == (ushort)MouseAxis.ScrollX && ScrollHorizontal)
            {
                SetScrollOffset(
                    scrollOffset + new Vector2(-e.Value * WheelSpeed, 0f)
                );

                e.Consumed = true;
            }
        }

        public override void Draw()
        {
            //DrawBorderRect(Rect);
        }
    }
}

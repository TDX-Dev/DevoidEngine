using DevoidEngine.InputSystem;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public enum UIScrollBarOrientation
    {
        Horizontal,
        Vertical
    }

    public class UIScrollBar : UINode
    {
        public override string TypeName => "UIScrollBar";

        public UIScrollBarOrientation Orientation { get; set; }

        public float MinimumThumbSize = 24f;

        public UIScrollBarThumb Thumb { get; }

        public float ContentSize { get; private set; }
        public float ViewportSize { get; private set; }
        public float ScrollValue { get; private set; }
        public float MaxScrollValue { get; private set; }

        public float TrackLength =>
            Orientation == UIScrollBarOrientation.Vertical
                ? Rect.Size.Y
                : Rect.Size.X;

        public float ThumbLength
        {
            get
            {
                if (ContentSize <= 0f || ContentSize <= ViewportSize)
                    return TrackLength;

                return Math.Clamp(
                    TrackLength * ViewportSize / ContentSize,
                    Math.Min(MinimumThumbSize, TrackLength),
                    TrackLength
                );
            }
        }

        public float ThumbTravel => Math.Max(0f, TrackLength - ThumbLength);

        public Action<float>? ValueChanged;

        public UIScrollBar()
        {
            MouseFilter = UIMouseFilterMode.Stop;

            Thumb = new UIScrollBarThumb();
            AddInternalUIChild(Thumb);
        }

        public void SetScroll(float value, float contentSize, float viewportSize)
        {
            ContentSize = Math.Max(0f, contentSize);
            ViewportSize = Math.Max(0f, viewportSize);

            MaxScrollValue = Math.Max(0f, ContentSize - ViewportSize);
            ScrollValue = Math.Clamp(value, 0f, MaxScrollValue);

            UpdateThumb();
        }

        public void SetValueFromThumbPosition(float position)
        {
            if (ThumbTravel <= 0f)
                return;

            float normalized = Math.Clamp(position / ThumbTravel, 0f, 1f);
            float newValue = normalized * MaxScrollValue;

            if (Math.Abs(newValue - ScrollValue) < 0.001f)
                return;

            ScrollValue = newValue;

            UpdateThumb();
            ValueChanged?.Invoke(ScrollValue);
        }

        private void UpdateThumb()
        {
            float position = MaxScrollValue > 0f
                ? ScrollValue / MaxScrollValue * ThumbTravel
                : 0f;

            Vector2 thumbPosition = Orientation == UIScrollBarOrientation.Vertical
                ? new Vector2(Rect.Position.X, Rect.Position.Y + position)
                : new Vector2(Rect.Position.X + position, Rect.Position.Y);

            Vector2 thumbSize = Orientation == UIScrollBarOrientation.Vertical
                ? new Vector2(Rect.Size.X, ThumbLength)
                : new Vector2(ThumbLength, Rect.Size.Y);

            Thumb.Arrange(new Rect(thumbPosition, thumbSize));
        }

        public override void ArrangeCore()
        {
            UpdateThumb();
        }

        public override void Draw()
        {
            DrawBorderRect(Rect);
        }

        public override void OnMouseDownEvent(ref InputEvent e, Vector2 mousePosition)
        {
            float position = Orientation == UIScrollBarOrientation.Vertical
                ? mousePosition.Y - Rect.Position.Y - ThumbLength * 0.5f
                : mousePosition.X - Rect.Position.X - ThumbLength * 0.5f;

            SetValueFromThumbPosition(position);
        }

    }
}
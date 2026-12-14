using DevoidEngine.InputSystem;
using DevoidEngine.UI.Text;
using DevoidEngine.UI.ThemeSystem;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class UILabelNode : UINode
    {
        public override string TypeName => "Label";

        private string _text = string.Empty;
        private TextOverflow _overflow = TextOverflow.None;
        private TextHorizontalAlignment _horizontalAlignment = TextHorizontalAlignment.Left;
        private TextVerticalAlignment _verticalAlignment = TextVerticalAlignment.Top;

        public string Text
        {
            get => _text;
            set
            {
                if (_text == value)
                    return;

                _text = value ?? string.Empty;
                MarkLayoutDirty(LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange);
                QueueCanvasItemRedraw();
            }
        }

        public TextOverflow Overflow
        {
            get => _overflow;
            set
            {
                if (_overflow == value)
                    return;

                _overflow = value;
                MarkLayoutDirty(LayoutDirtyFlags.Measure | LayoutDirtyFlags.Arrange);
                QueueCanvasItemRedraw();
            }
        }

        public TextHorizontalAlignment HorizontalAlignment
        {
            get => _horizontalAlignment;
            set
            {
                if (_horizontalAlignment == value)
                    return;

                _horizontalAlignment = value;
                QueueCanvasItemRedraw();
            }
        }

        public TextVerticalAlignment VerticalAlignment
        {
            get => _verticalAlignment;
            set
            {
                if (_verticalAlignment == value)
                    return;

                _verticalAlignment = value;
                QueueCanvasItemRedraw();
            }
        }
        public UILabelNode()
        {
            MouseFilter = UIMouseFilterMode.Stop;
        }
        public override Vector2 MeasureCore(Vector2 availableSize)
        {
            Font? font = GetFont(StyleKeys.Font);
            float fontSize = GetFontSize(StyleKeys.FontSize);

            if (font == null || string.IsNullOrEmpty(Text))
                return Vector2.Zero;

            return MeasureText(
                Text,
                font,
                fontSize,
                Overflow,
                availableSize);
        }

        public override void OnMouseDownEvent(ref InputEvent e)
        {
            //Console.WriteLine($"LABEL MOUSE DOWN: {e.Control}");
        }
        public override void OnMouseUpEvent(ref InputEvent e)
        {
            //Console.WriteLine($"LABEL MOUSE UP: {e.Control}");
        }

        //public override void OnMouseScrollEvent(ref InputEvent e)
        //{
        //    PositionOffset = new(0, PositionOffset.Y + e.Value);
        //}

        public override void OnMouseEnterEvent(ref InputEvent e)
        {
            //Console.WriteLine("Mouse entered label");
        }

        public override void OnMouseLeaveEvent(ref InputEvent e)
        {
            //Console.WriteLine("Mouse left label");
        }

        public override void Draw()
        {
            Font? font = GetFont(StyleKeys.Font);
            float fontSize = GetFontSize(StyleKeys.FontSize);
            Vector4 fontColor = GetColor(StyleKeys.FontColor);

            if (font == null || string.IsNullOrEmpty(Text))
                return;

            ClipRect = Rect;
            DrawText(Text, Rect, font, fontSize, fontColor, HorizontalAlignment, VerticalAlignment, Overflow);
        }
    }
}

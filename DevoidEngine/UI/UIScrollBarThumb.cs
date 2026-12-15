
using DevoidEngine.InputSystem;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class UIScrollBarThumb : UINode
    {
        public override string TypeName => "UIScrollBarThumb";

        private bool dragging;
        private float dragOffset;

        private UIScrollBar? ScrollBar => UIParent as UIScrollBar;

        public UIScrollBarThumb()
        {
            MouseFilter = UIMouseFilterMode.Stop;
        }



        public override void OnMouseDownEvent(ref InputEvent e, Vector2 mousePosition)
        {
            if (ScrollBar == null)
                return;

            dragging = true;

            dragOffset = ScrollBar.Orientation == UIScrollBarOrientation.Vertical
                ? mousePosition.Y - Rect.Position.Y
                : mousePosition.X - Rect.Position.X;

            e.Consumed = true;
        }

        public override void OnMouseDragEvent(ref InputEvent e, Vector2 mousePosition)
        {
            if (!dragging || ScrollBar == null)
                return;

            mousePosition = GlobalMousePosition;

            float pointerPosition = ScrollBar.Orientation == UIScrollBarOrientation.Vertical
                ? mousePosition.Y - ScrollBar.Rect.Position.Y
                : mousePosition.X - ScrollBar.Rect.Position.X;

            ScrollBar.SetValueFromThumbPosition(pointerPosition - dragOffset);
            e.Consumed = true;
        }

        public override void OnMouseUpEvent(ref InputEvent e)
        {
            if (!dragging)
                return;

            dragging = false;
            e.Consumed = true;
        }

        public override void Draw()
        {
            DrawRect(Rect, GetStateColor("scrollbar_thumb"));
        }
    }
}

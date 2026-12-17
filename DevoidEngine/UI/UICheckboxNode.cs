
using DevoidEngine.InputSystem;
using DevoidEngine.UI.ThemeSystem;
using DevoidEngine.UI.ThemeSystem.Styleboxes;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class UICheckboxNode : UINode
    {
        public override string TypeName => "CheckboxNode";

        public event Action<bool>? Toggled;

        private bool buttonPressed;
        private bool disabled;

        public bool Disabled
        {
            get => disabled;
            set
            {
                if (disabled == value)
                    return;

                disabled = value;

                if (disabled)
                    SetState(UIState.Pressed | UIState.Hover, false);

                SetState(UIState.Disabled, disabled);
                QueueCanvasItemRedraw();
            }
        }

        public bool ButtonPressed
        {
            get => buttonPressed;
            set
            {
                if (buttonPressed == value)
                    return;

                buttonPressed = value;

                QueueCanvasItemRedraw();
                Toggled?.Invoke(buttonPressed);
            }
        }

        public UICheckboxNode()
        {
            MouseFilter = UIMouseFilterMode.Stop;
            MinSize = new(25);
        }

        public override void OnMouseDownEvent(ref InputEvent e, Vector2 mousePosition)
        {
            if (Disabled || e.ControlType != InputValueType.Bool || e.Value == 0f)
                return;

            ButtonPressed = !ButtonPressed;
            e.Consumed = true;
        }

        public override void Draw()
        {
            StyleBox? styleBox = GetStateStyleBox();

            if (styleBox is not StyleBoxFlat flat)
                return;

            DrawBorderRect(Rect, Colors.SandyBrown);

            DrawRectStyled(Rect, flat.BackgroundColor, flat.BorderColor, (int)flat.BorderWidth, flat.BorderRadius);

            if (!ButtonPressed)
                return;

            float inset = Rect.Size.X * 0.2f;

            DrawRect(new Rect(Rect.Position + new Vector2(inset), Rect.Size - new Vector2(inset * 2f)), GetColor(StyleKeys.Active));
        }
    }
}

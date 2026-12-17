using DevoidEngine.InputSystem;
using DevoidEngine.InputSystem.InputDevices;
using DevoidEngine.UI.Text;
using DevoidEngine.UI.ThemeSystem.Styleboxes;

namespace DevoidEngine.UI
{
    public class UIInputFieldNode : UIFlexboxNode
    {
        public override string TypeName => "InputFieldNode";

        public readonly UILabelNode Label;

        private bool isFocused;

        public UIInputFieldNode()
        {
            Focusable = true;
            MouseFilter = UIMouseFilterMode.Stop;
            ClipContents = true;
            MinSize = new(25);

            Label = new UILabelNode
            {
                Layout =
                {
                    FlexGrowCross = 1,
                    FlexGrowMain = 0
                },
                HorizontalAlignment = TextHorizontalAlignment.Left,
                VerticalAlignment = TextVerticalAlignment.Center,
                Text = "Input Field",
                MouseFilter = UIMouseFilterMode.Pass,
                //Overflow = TextOverflow.Wrap
            };
            HeightMode = SizeMode.FitContent;
            Padding = Padding.GetAll(10);

            AddInternalUIChild(Label);
        }

        public override void OnFocusEntered()
        {
            isFocused = true;
        }

        public override void OnFocusExited()
        {
            isFocused = false;
        }

        public override void OnUIInput(ref InputEvent e)
        {
            if (e.DeviceType != InputDeviceType.Keyboard || !isFocused)
                return;

            // Character input is separate from keyboard key presses.
            if (e.EventType == InputEventType.Text)
            {
                if (!char.IsControl(e.Character))
                {
                    Label.Text = Label.Text + e.Character.ToString();
                }

                e.Consumed = true;
                return;
            }

            if (e.EventType != InputEventType.Button ||
                e.ControlType != InputValueType.Bool)
                return;

            Keys key = (Keys)e.Control;
            bool pressed = e.Value != 0f;

            // Track modifiers on both press and release.
            //switch (key)
            //{
            //    case Keys.LeftControl:
            //    case Keys.RightControl:
            //        controlPressed = pressed;
            //        e.Consumed = true;
            //        return;

            //    case Keys.LeftShift:
            //    case Keys.RightShift:
            //        shiftPressed = pressed;
            //        e.Consumed = true;
            //        return;
            //}

            if (!pressed)
                return;

            //switch (key)
            //{
            //    case Keys.A when controlPressed:
            //        SelectAll();
            //        break;

            //    case Keys.Left:
            //        MoveCaret(-1, shiftPressed);
            //        break;

            //    case Keys.Right:
            //        MoveCaret(1, shiftPressed);
            //        break;

            //    case Keys.Home:
            //        SetCaret(0, shiftPressed);
            //        break;

            //    case Keys.End:
            //        SetCaret(_text.Length, shiftPressed);
            //        break;

            //    case Keys.Backspace:
            //        if (!ReadOnly)
            //            Backspace();
            //        break;

            //    case Keys.Delete:
            //        if (!ReadOnly)
            //            Delete();
            //        break;

            //    case Keys.Enter:
            //    case Keys.KpEnter:
            //        Submitted?.Invoke(_text);
            //        break;

            //    case Keys.Escape:
            //        ReleaseFocus();
            //        break;

            //    default:
            //        return;
            //}

            QueueCanvasItemRedraw();
            e.Consumed = true;
        }

        public override void Draw()
        {
            StyleBox? styleBox = GetStateStyleBox();

            if (styleBox is StyleBoxFlat sboxFlat)
            {
                DrawRectStyled(
                    Rect,
                    sboxFlat.BackgroundColor,
                    sboxFlat.BorderColor,
                    (int)sboxFlat.BorderWidth,
                    sboxFlat.BorderRadius
                );
            }
        }
    }
}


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
        private string _text = string.Empty;
        private int caretIndex;

        public string Text
        {
            get => _text;
            set
            {
                _text = value ?? string.Empty;
                caretIndex = Math.Clamp(caretIndex, 0, _text.Length);
                Label.Text = _text;
                QueueCanvasItemRedraw();
            }
        }

        public UIInputFieldNode()
        {
            Focusable = true;
            MouseFilter = UIMouseFilterMode.Stop;
            ClipContents = true;

            Label = new UILabelNode
            {
                Layout =
                {
                    FlexGrowCross = 1,
                    FlexGrowMain = 0
                },
                HorizontalAlignment = TextHorizontalAlignment.Left,
                VerticalAlignment = TextVerticalAlignment.Center,
                Text = string.Empty,
                MouseFilter = UIMouseFilterMode.Pass
            };

            MinSize = new(0, 40);

            HeightMode = SizeMode.FitContent;
            Padding = Padding.GetAll(10);

            AddInternalUIChild(Label);
        }

        public override void OnFocusEntered()
        {
            isFocused = true;
            QueueCanvasItemRedraw();
        }

        public override void OnFocusExited()
        {
            isFocused = false;
            QueueCanvasItemRedraw();
        }

        public override void OnUIInput(ref InputEvent e)
        {
            if (!isFocused || e.DeviceType != InputDeviceType.Keyboard)
                return;

            // Character input is separate from keyboard key presses.
            if (e.EventType == InputEventType.Text)
            {
                if (!char.IsControl(e.Character))
                {
                    _text = _text.Insert(caretIndex, e.Character.ToString());
                    caretIndex++;
                    Label.Text = _text;
                    QueueCanvasItemRedraw();
                }

                e.Consumed = true;
                return;
            }

            if (e.EventType != InputEventType.Button || e.ControlType != InputValueType.Float)
                return;

            bool pressed = e.Value != 0f;

            // Only handle key presses, not releases.
            if (!pressed)
                return;

            Keys key = (Keys)e.Control;

            switch (key)
            {
                case Keys.Backspace:
                    Backspace();
                    break;

                default:
                    return;
            }

            e.Consumed = true;
        }

        private void Backspace()
        {
            if (caretIndex <= 0)
                return;

            _text = _text.Remove(caretIndex - 1, 1);
            caretIndex--;

            Label.Text = _text;
            QueueCanvasItemRedraw();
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


using DevoidEngine.InputSystem;
using DevoidEngine.InputSystem.InputDevices;
using DevoidEngine.UI.Text;
using DevoidEngine.UI.ThemeSystem;
using DevoidEngine.UI.ThemeSystem.Styleboxes;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class UIInputFieldNode : UIFlexboxNode
    {
        public override string TypeName => "InputFieldNode";

        public readonly UILabelNode Label;

        public event Action<string>? TextChanged;
        public event Action<string>? TextSubmitted;

        private string _text = string.Empty;
        private int caretIndex;
        private int selectionAnchor;

        private bool isFocused;
        private bool isSelecting;
        private bool controlPressed;
        private bool shiftPressed;

        private float caretBlinkTimer;
        private bool caretVisible = true;

        private const float CaretBlinkInterval = 0.5f;

        public string Text
        {
            get => _text;
            set
            {
                value ??= string.Empty;

                if (_text == value)
                    return;

                _text = value;
                caretIndex = Math.Clamp(caretIndex, 0, _text.Length);
                selectionAnchor = caretIndex;

                UpdateLabel();
                QueueCanvasItemRedraw();
            }
        }

        public int CaretIndex => caretIndex;

        public int SelectionStart => Math.Min(caretIndex, selectionAnchor);
        public int SelectionEnd => Math.Max(caretIndex, selectionAnchor);
        public int SelectionLength => SelectionEnd - SelectionStart;

        public bool HasSelection => SelectionLength > 0;

        public bool ReadOnly { get; set; }

        public bool Editable { get; set; } = true;

        public int MaxLength { get; set; } = 0;

        public bool CaretEnabled { get; set; } = true;

        public Vector4 SelectionColor { get; set; } = new(0.2f, 0.4f, 0.8f, 0.65f);

        public Vector4 CaretColor { get; set; } = Vector4.One;

        public string PlaceholderText { get; set; } = "Input Field";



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
                Text = PlaceholderText,
                MouseFilter = UIMouseFilterMode.Pass
            };

            MinSize = new(0, 40);

            HeightMode = SizeMode.FitContent;
            Padding = Padding.GetAll(10);

            AddInternalUIChild(Label);
        }

        private void UpdateLabel()
        {
            Label.Text = _text.Length == 0
                ? PlaceholderText
                : _text;
        }

        private void ResetCaretBlink()
        {
            caretBlinkTimer = 0f;
            caretVisible = true;
            QueueCanvasItemRedraw();
        }

        protected override void OnTick(float dt)
        {
            if (!isFocused || !CaretEnabled)
                return;

            caretBlinkTimer += dt;

            if (caretBlinkTimer >= CaretBlinkInterval)
            {
                caretBlinkTimer %= CaretBlinkInterval;
                caretVisible = !caretVisible;
                QueueCanvasItemRedraw();
            }
        }

        public override void OnFocusEntered()
        {
            isFocused = true;
            ResetCaretBlink();
        }

        public override void OnFocusExited()
        {
            isFocused = false;
            isSelecting = false;

            controlPressed = false;
            shiftPressed = false;

            QueueCanvasItemRedraw();
        }

        public override void OnMouseDownEvent(ref InputEvent e, Vector2 mousePosition)
        {
            GrabFocus();

            int index = GetCaretIndexAtPosition(mousePosition);

            caretIndex = index;
            selectionAnchor = index;

            isSelecting = true;

            ResetCaretBlink();
        }

        public override void OnMouseDragEvent(ref InputEvent e, Vector2 mousePosition)
        {
            if (!isSelecting)
                return;

            caretIndex = GetCaretIndexAtPosition(mousePosition);

            ResetCaretBlink();
        }

        public override void OnMouseUpEvent(ref InputEvent e)
        {
            isSelecting = false;
        }

        public override void OnUIInput(ref InputEvent e)
        {
            if (!isFocused || e.DeviceType != InputDeviceType.Keyboard)
                return;

            if (e.EventType == InputEventType.Text)
            {
                if (ReadOnly || !Editable)
                    return;

                if (!char.IsControl(e.Character))
                    InsertText(e.Character.ToString());

                e.Consumed = true;
                return;
            }

            if (e.EventType != InputEventType.Button ||
                e.ControlType != InputValueType.Float)
                return;

            Keys key = (Keys)e.Control;
            bool pressed = e.Value != 0f;

            if (key == Keys.LeftControl || key == Keys.RightControl)
            {
                controlPressed = pressed;
                return;
            }

            if (key == Keys.LeftShift || key == Keys.RightShift)
            {
                shiftPressed = pressed;
                return;
            }

            if (!pressed)
                return;

            HandleKeyPress(key, ref e);
        }

        private void HandleKeyPress(Keys key, ref InputEvent e)
        {
            switch (key)
            {
                case Keys.Left:
                    MoveCaret(-1);
                    break;

                case Keys.Right:
                    MoveCaret(1);
                    break;

                case Keys.Home:
                    SetCaret(0);
                    break;

                case Keys.End:
                    SetCaret(_text.Length);
                    break;

                case Keys.Backspace:
                    if (!ReadOnly && Editable)
                        Backspace();
                    break;

                case Keys.Delete:
                    if (!ReadOnly && Editable)
                        Delete();
                    break;

                case Keys.A when controlPressed:
                    SelectAll();
                    break;

                case Keys.Enter:
                    TextSubmitted?.Invoke(_text);
                    break;

                default:
                    return;
            }

            e.Consumed = true;
            ResetCaretBlink();
        }

        private void SetCaret(int index)
        {
            caretIndex = Math.Clamp(index, 0, _text.Length);

            if (!shiftPressed)
                selectionAnchor = caretIndex;

            QueueCanvasItemRedraw();
        }

        private void MoveCaret(int direction)
        {
            if (!shiftPressed && HasSelection)
            {
                caretIndex = direction < 0
                    ? SelectionStart
                    : SelectionEnd;

                selectionAnchor = caretIndex;
            }
            else
            {
                caretIndex = Math.Clamp(
                    caretIndex + direction,
                    0,
                    _text.Length
                );

                if (!shiftPressed)
                    selectionAnchor = caretIndex;
            }

            QueueCanvasItemRedraw();
        }

        public void SelectAll()
        {
            selectionAnchor = 0;
            caretIndex = _text.Length;

            QueueCanvasItemRedraw();
        }

        public void ClearSelection()
        {
            selectionAnchor = caretIndex;
            QueueCanvasItemRedraw();
        }

        private void InsertText(string text)
        {
            if (ReadOnly || !Editable || string.IsNullOrEmpty(text))
                return;

            DeleteSelectionInternal();

            if (MaxLength > 0)
            {
                int available = MaxLength - _text.Length;

                if (available <= 0)
                    return;

                if (text.Length > available)
                    text = text[..available];
            }

            _text = _text.Insert(caretIndex, text);

            caretIndex += text.Length;
            selectionAnchor = caretIndex;

            UpdateLabel();
            TextChanged?.Invoke(_text);

            ResetCaretBlink();
        }

        private void Backspace()
        {
            if (HasSelection)
            {
                DeleteSelection();
                return;
            }

            if (caretIndex <= 0)
                return;

            _text = _text.Remove(caretIndex - 1, 1);

            caretIndex--;
            selectionAnchor = caretIndex;

            UpdateLabel();
            TextChanged?.Invoke(_text);
        }

        private void Delete()
        {
            if (HasSelection)
            {
                DeleteSelection();
                return;
            }

            if (caretIndex >= _text.Length)
                return;

            _text = _text.Remove(caretIndex, 1);

            selectionAnchor = caretIndex;

            UpdateLabel();
            TextChanged?.Invoke(_text);
        }

        public void DeleteSelection()
        {
            if (!HasSelection)
                return;

            DeleteSelectionInternal();

            UpdateLabel();
            TextChanged?.Invoke(_text);
        }

        private void DeleteSelectionInternal()
        {
            if (!HasSelection)
                return;

            int start = SelectionStart;
            int length = SelectionLength;

            _text = _text.Remove(start, length);

            caretIndex = start;
            selectionAnchor = start;

            UpdateLabel();
            QueueCanvasItemRedraw();
        }

        private float GetTextWidth(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0f;

            Font? font = Label.GetFont(StyleKeys.Font);

            if (font == null)
                return 0f;

            return MeasureText(
                text,
                font,
                Label.GetFontSize(StyleKeys.FontSize),
                TextOverflow.Wrap,
                new Vector2(float.PositiveInfinity, float.PositiveInfinity)
            ).X;
        }

        private float GetCaretLocalX(int index)
        {
            string prefix = _text[..Math.Clamp(index, 0, _text.Length)];

            return Label.Rect.Position.X + GetTextWidth(prefix);
        }

        private int GetCaretIndexAtPosition(Vector2 viewportPosition)
        {
            Vector2 localPosition = GetLocalMousePosition(viewportPosition);

            float relativeX = localPosition.X - Label.Rect.Position.X;

            int low = 0;
            int high = _text.Length;

            while (low < high)
            {
                int middle = (low + high) / 2;

                float width = GetTextWidth(_text[..middle]);

                if (width < relativeX)
                    low = middle + 1;
                else
                    high = middle;
            }

            if (low > 0)
            {
                float previousWidth = GetTextWidth(_text[..(low - 1)]);
                float currentWidth = GetTextWidth(_text[..low]);

                if (relativeX - previousWidth < currentWidth - relativeX)
                    low--;
            }

            return Math.Clamp(low, 0, _text.Length);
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

            if (isFocused && HasSelection)
                DrawSelection();

            if (isFocused && CaretEnabled && caretVisible)
                DrawCaret();
        }

        private void DrawSelection()
        {
            float startX = GetCaretLocalX(SelectionStart);
            float endX = GetCaretLocalX(SelectionEnd);

            float fontSize = Label.GetFontSize(StyleKeys.FontSize);

            float y = Label.Rect.Position.Y +
                (Label.Rect.Size.Y - fontSize) * 0.5f;

            DrawRectStyled(
                new Rect(
                    new Vector2(startX, y),
                    new Vector2(Math.Max(1f, endX - startX), fontSize)
                ),
                SelectionColor,
                Vector4.Zero,
                0,
                Vector4.Zero
            );
        }

        private void DrawCaret()
        {
            float x = GetCaretLocalX(caretIndex);

            Console.WriteLine(x);

            float fontSize = Label.GetFontSize(StyleKeys.FontSize);

            float y = Label.Rect.Position.Y +
                (Label.Rect.Size.Y - fontSize) * 0.5f;

            DrawRectStyled(
                new Rect(
                    new Vector2(x, y),
                    new Vector2(2f, fontSize)
                ),
                CaretColor,
                Vector4.Zero,
                0,
                Vector4.Zero
            );
        }
    }
}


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
        private float preferredCaretX = -1f;

        private bool isFocused;
        private bool isSelecting;
        private bool controlPressed;
        private bool shiftPressed;
        private bool textLayoutDirty = true;

        private float caretBlinkTimer;
        private bool caretVisible = true;

        private readonly TextLayoutResult textLayout = new();

        private const float CaretBlinkInterval = 0.5f;
        private const float CaretWidth = 2f;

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

                InvalidateTextLayout();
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
        public bool Multiline { get; set; }
        public int MaxLength { get; set; }
        public bool CaretEnabled { get; set; } = true;

        public Vector4 SelectionColor { get; set; } = new(0.2f, 0.4f, 0.8f, 0.65f);
        public Vector4 CaretColor { get; set; } = Vector4.One;
        public string PlaceholderText { get; set; } = "Enter Text Here";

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
                Overflow = TextOverflow.Wrap,
                MouseFilter = UIMouseFilterMode.Pass
            };

            MinSize = new(0, 40);
            HeightMode = SizeMode.FitContent;
            Padding = Padding.GetAll(10);

            AddInternalUIChild(Label);
        }

        private void UpdateLabel()
        {
            Label.Text = _text.Length == 0 ? PlaceholderText : _text;
            InvalidateTextLayout();
        }

        private void InvalidateTextLayout()
        {
            textLayoutDirty = true;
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
            preferredCaretX = -1f;
            QueueCanvasItemRedraw();
        }

        public override void OnMouseDownEvent(ref InputEvent e, Vector2 mousePosition)
        {
            GrabFocus();

            caretIndex = GetCaretIndexAtPosition(mousePosition);
            selectionAnchor = caretIndex;
            preferredCaretX = -1f;
            isSelecting = true;

            ResetCaretBlink();
        }

        public override void OnMouseDragEvent(ref InputEvent e, Vector2 mousePosition)
        {
            if (!isSelecting)
                return;

            caretIndex = GetCaretIndexAtPosition(mousePosition);
            preferredCaretX = -1f;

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
                    MoveCaretHorizontal(-1);
                    break;

                case Keys.Right:
                    MoveCaretHorizontal(1);
                    break;

                case Keys.Up:
                    MoveCaretVertical(-1);
                    break;

                case Keys.Down:
                    MoveCaretVertical(1);
                    break;

                case Keys.Home:
                    MoveCaretToLineBoundary(false);
                    break;

                case Keys.End:
                    MoveCaretToLineBoundary(true);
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
                    if (Multiline && !ReadOnly && Editable)
                        InsertText("\n");
                    else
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

            preferredCaretX = -1f;
            QueueCanvasItemRedraw();
        }

        private void MoveCaretHorizontal(int direction)
        {
            if (!shiftPressed && HasSelection)
            {
                caretIndex = direction < 0 ? SelectionStart : SelectionEnd;
                selectionAnchor = caretIndex;
            }
            else
            {
                caretIndex = Math.Clamp(caretIndex + direction, 0, _text.Length);

                if (!shiftPressed)
                    selectionAnchor = caretIndex;
            }

            preferredCaretX = -1f;
            QueueCanvasItemRedraw();
        }

        private void MoveCaretVertical(int direction)
        {
            UpdateTextLayout();

            int currentLine = GetLineForCharacter(caretIndex);
            int targetLine = Math.Clamp(currentLine + direction, 0, textLayout.LineCount - 1);

            if (targetLine == currentLine)
                return;

            Vector2 currentPosition = GetCaretLayoutPosition(caretIndex);

            if (preferredCaretX < 0f)
                preferredCaretX = currentPosition.X;

            caretIndex = GetCharacterAtLineX(targetLine, preferredCaretX);

            if (!shiftPressed)
                selectionAnchor = caretIndex;

            QueueCanvasItemRedraw();
        }

        private void MoveCaretToLineBoundary(bool end)
        {
            UpdateTextLayout();

            int line = GetLineForCharacter(caretIndex);

            caretIndex = end
                ? textLayout.LineCharacterEnds[line]
                : textLayout.LineCharacterStarts[line];

            if (!shiftPressed)
                selectionAnchor = caretIndex;

            preferredCaretX = -1f;
            QueueCanvasItemRedraw();
        }

        private int GetLineForCharacter(int characterIndex)
        {
            for (int i = 0; i < textLayout.LineCount; i++)
            {
                if (characterIndex >= textLayout.LineCharacterStarts[i] &&
                    characterIndex <= textLayout.LineCharacterEnds[i])
                    return i;
            }

            return Math.Max(0, textLayout.LineCount - 1);
        }

        private int GetCharacterAtLineX(int line, float x)
        {
            int start = textLayout.LineCharacterStarts[line];
            int end = textLayout.LineCharacterEnds[line];

            int bestIndex = start;
            float bestDistance = float.MaxValue;

            for (int i = start; i <= end; i++)
            {
                Vector2 position = GetCaretLayoutPosition(i);
                float distance = Math.Abs(position.X - x);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        public void SelectAll()
        {
            selectionAnchor = 0;
            caretIndex = _text.Length;
            preferredCaretX = -1f;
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

            if (!Multiline)
                text = text.Replace("\n", string.Empty).Replace("\r", string.Empty);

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

            InvalidateTextLayout();
            UpdateLabel();
            TextChanged?.Invoke(_text);
            preferredCaretX = -1f;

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

            InvalidateTextLayout();
            UpdateLabel();
            TextChanged?.Invoke(_text);
            preferredCaretX = -1f;

            ResetCaretBlink();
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

            InvalidateTextLayout();
            UpdateLabel();
            TextChanged?.Invoke(_text);
            preferredCaretX = -1f;

            ResetCaretBlink();
        }

        public void DeleteSelection()
        {
            if (!HasSelection)
                return;

            DeleteSelectionInternal();

            InvalidateTextLayout();
            UpdateLabel();
            TextChanged?.Invoke(_text);
            preferredCaretX = -1f;

            ResetCaretBlink();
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

            InvalidateTextLayout();
            QueueCanvasItemRedraw();
        }

        private TextLayoutSettings CreateTextLayoutSettings(Font font)
        {
            return new TextLayoutSettings
            {
                FontSize = Label.GetFontSize(StyleKeys.FontSize),
                MaxWidth = Label.Rect.Size.X,
                MaxHeight = Label.Rect.Size.Y,
                Overflow = TextOverflow.Wrap,
                HorizontalAlignment = Label.HorizontalAlignment,
                VerticalAlignment = Label.VerticalAlignment
            };
        }

        private void UpdateTextLayout()
        {
            if (!textLayoutDirty)
                return;

            textLayoutDirty = false;

            Font? font = Label.GetFont(StyleKeys.Font);

            if (font == null)
            {
                textLayout.Clear();
                return;
            }

            TextLayoutSettings settings = CreateTextLayoutSettings(font);
            TextLayout.Layout(font, _text, settings, textLayout);
        }

        private Vector2 GetCaretLayoutPosition(int index)
        {
            UpdateTextLayout();
            return textLayout.GetCaretPosition(Math.Clamp(index, 0, _text.Length));
        }

        private Vector2 GetCaretLocalPosition(int index)
        {
            return Label.Rect.Position + GetCaretLayoutPosition(index);
        }

        private int GetCaretIndexAtPosition(Vector2 viewportPosition)
        {
            UpdateTextLayout();

            if (textLayout.LineCount == 0)
                return 0;

            Vector2 localPosition = GetLocalMousePosition(viewportPosition);
            Vector2 labelPosition = localPosition - Label.Rect.Position;

            int closestLine = 0;
            float closestYDistance = float.MaxValue;

            for (int line = 0; line < textLayout.LineCount; line++)
            {
                float y = textLayout.LinePositionsY[line];
                float distance = Math.Abs(labelPosition.Y - y);

                if (distance < closestYDistance)
                {
                    closestYDistance = distance;
                    closestLine = line;
                }
            }

            return GetCharacterAtLineX(closestLine, labelPosition.X);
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
            UpdateTextLayout();

            if (textLayout.LineCount == 0 || !HasSelection)
                return;

            Font? font = Label.GetFont(StyleKeys.Font);
            if (font == null)
                return;

            float scale = Label.GetFontSize(StyleKeys.FontSize) / font.ReferenceSize;
            float lineHeight = font.LineHeight * scale;
            float ascent = font.Ascent * scale;

            int selectionStart = SelectionStart;
            int selectionEnd = SelectionEnd;

            for (int line = 0; line < textLayout.LineCount; line++)
            {
                int glyphStart = textLayout.LineStarts[line];
                int glyphEnd = line + 1 < textLayout.LineCount
                    ? textLayout.LineStarts[line + 1]
                    : textLayout.Glyphs.Count;

                int firstSelectedGlyph = -1;
                int lastSelectedGlyph = -1;

                for (int i = glyphStart; i < glyphEnd; i++)
                {
                    PositionedGlyph glyph = textLayout.Glyphs[i];

                    if (glyph.CharacterIndex < selectionStart ||
                        glyph.CharacterIndex >= selectionEnd)
                        continue;

                    if (firstSelectedGlyph == -1)
                        firstSelectedGlyph = i;

                    lastSelectedGlyph = i;
                }

                if (firstSelectedGlyph == -1)
                    continue;

                PositionedGlyph first = textLayout.Glyphs[firstSelectedGlyph];
                PositionedGlyph last = textLayout.Glyphs[lastSelectedGlyph];

                float x = first.Position.X;
                float width = (last.Position.X + last.Advance) - x;
                float y = textLayout.LinePositionsY[line] - ascent;

                if (width <= 0f)
                    continue;

                DrawRectStyled(
                    new Rect(
                        Label.Rect.Position + new Vector2(x, y),
                        new Vector2(width, lineHeight)
                    ),
                    SelectionColor,
                    Vector4.Zero,
                    0,
                    Vector4.Zero
                );
            }
        }


        private float GetLineHeight()
        {
            Font? font = Label.GetFont(StyleKeys.Font);

            if (font == null)
                return Label.GetFontSize(StyleKeys.FontSize);

            return font.LineHeight * (Label.GetFontSize(StyleKeys.FontSize) / font.ReferenceSize);
        }

        private void DrawCaret()
        {
            Vector2 position = GetCaretLocalPosition(caretIndex);
            Font? font = Label.GetFont(StyleKeys.Font);

            if (font == null)
                return;

            float scale = Label.GetFontSize(StyleKeys.FontSize) / font.ReferenceSize;
            float lineHeight = font.LineHeight * scale;
            float y = position.Y - font.Ascent * scale;

            DrawRectStyled(
                new Rect(
                    new Vector2(position.X, y),
                    new Vector2(CaretWidth, lineHeight)
                ),
                CaretColor,
                Vector4.Zero,
                0,
                Vector4.Zero
            );
        }
    }
}

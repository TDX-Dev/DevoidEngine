
using DevoidEngine.InputSystem;
using DevoidEngine.UI.Text;
using DevoidEngine.UI.ThemeSystem;
using DevoidEngine.UI.ThemeSystem.Styleboxes;
using System.Numerics;

namespace DevoidEngine.UI
{
    public class UIButtonNode : UIFlexboxNode
    {
        public override string TypeName => "ButtonNode";
        public event Action? OnPressed;
        private bool disabled;
        private bool showIcon;

        public readonly UITextureRectNode Icon;
        public readonly UILabelNode Label;

        public bool Disabled
        {
            get => disabled;
            set
            {
                if (disabled == value)
                    return;

                disabled = value;

                if (disabled)
                {
                    SetState(UIState.Pressed | UIState.Hover, false);
                    SetState(UIState.Disabled, true);
                    QueueCanvasItemRedraw();
                }

                UpdateButtonAppearance();
            }
        }
        public bool ShowIcon
        {
            get => showIcon;
            set
            {

                Icon.Visible = value;

                showIcon = value;
            }
        }
        public string Text
        {
            get => Label.Text;
            set
            {
                Label.Text = value;
            }
        }

        public UIButtonNode()
        {
            Align = AlignItems.Stretch;
            Justify = JustifyContent.Center;
            MouseFilter = UIMouseFilterMode.Stop;

            Icon = new UITextureRectNode
            {
                Layout =
                {
                    FlexGrowCross = 1,
                    FlexGrowMain = 1
                }
            };

            Label = new UILabelNode
            {
                Layout =
                {
                    FlexGrowCross = 1,
                    FlexGrowMain = 1
                },
                HorizontalAlignment = TextHorizontalAlignment.Center,
                VerticalAlignment = TextVerticalAlignment.Center,
                Text = "Button",
                MouseFilter = UIMouseFilterMode.Pass,
                Overflow = TextOverflow.Wrap
            };

            ShowIcon = false;

            AddInternalUIChild(Icon);
            AddInternalUIChild(Label);

            UpdateButtonAppearance();
        }

        private static Vector4 InvertColor(Vector4 color)
        {
            return new Vector4(
                1f - color.X,
                1f - color.Y,
                1f - color.Z,
                color.W
            );
        }

        private Vector4 GetButtonColor()
        {
            if (Disabled)
                return GetColor(StyleKeys.Disabled);

            if (State.HasFlag(UIState.Pressed))
                return GetColor(StyleKeys.Pressed);

            if (State.HasFlag(UIState.Hover))
                return GetColor(StyleKeys.Hover);

            return GetColor(StyleKeys.Normal);
        }

        private void UpdateButtonAppearance()
        {
            QueueCanvasItemRedraw();

            Label?.AddColorOverride(
                StyleKeys.FontColor,
                InvertColor(GetButtonColor())
            );
        }

        public override void OnMouseDownEvent(ref InputEvent e, Vector2 mousePosition)
        {
            if (Disabled)
                return;
            OnPressed?.Invoke();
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

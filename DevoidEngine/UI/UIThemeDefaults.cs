using DevoidEngine.Core;
using DevoidEngine.UI.ThemeSystem;
using DevoidEngine.UI.ThemeSystem.Styleboxes;
using DevoidEngine.Util;
using System.Numerics;

namespace DevoidEngine.UI
{
    public static class UIThemeDefaults
    {
        private static readonly Lazy<UITheme> defaultTheme = new(CreateDefaultTheme);

        public static UITheme GetDefaultTheme()
        {
            return defaultTheme.Value;
        }

        private static UITheme CreateDefaultTheme()
        {
            var fontSize = 24;
            var theme = new UITheme();

            theme.SetFontSize(StyleKeys.FontSize, "Label", fontSize);
            theme.SetFont(StyleKeys.Font, "Label", FontHelper.LoadFont(Engine.GetEngineBaseResolvedPath("Content/Fonts/DMSansBold.ttf"), new()));

            theme.SetColor(StyleKeys.Background, "ColorRectNode", Colors.BlueprintBlue);

            theme.SetStyleBox(StyleKeys.Normal, "ButtonNode", new StyleBoxFlat() { BackgroundColor = new Vector4(1f) });
            theme.SetStyleBox(StyleKeys.Hover, "ButtonNode", new StyleBoxFlat() { BackgroundColor = new Vector4(0.82f, 0.82f, 0.82f, 1f) });
            theme.SetStyleBox(StyleKeys.Pressed, "ButtonNode", new StyleBoxFlat() { BackgroundColor = new Vector4(0.7f, 0.7f, 0.7f, 1f) });
            theme.SetStyleBox(StyleKeys.Disabled, "ButtonNode", new StyleBoxFlat() { BackgroundColor = new Vector4(0.45f, 0.45f, 0.45f, 1f) });
            //
            theme.SetStyleBox(StyleKeys.Normal, "CheckboxNode", new StyleBoxFlat() { BackgroundColor = new Vector4(0.7f, 0.7f, 0.7f, 1f) });
            theme.SetStyleBox(StyleKeys.Hover, "CheckboxNode", new StyleBoxFlat() { BackgroundColor = new Vector4(0.82f, 0.82f, 0.82f, 1f) });
            theme.SetStyleBox(StyleKeys.Pressed, "CheckboxNode", new StyleBoxFlat() { BackgroundColor = new Vector4(0.9f, 0.9f, 0.9f, 1f) });
            //
            theme.SetStyleBox(StyleKeys.Normal, "InputFieldNode", new StyleBoxFlat() { BackgroundColor = Colors.DarkGrayInput, BorderWidth = 2, BorderColor = Colors.Black });
            theme.SetStyleBox(StyleKeys.Focused, "InputFieldNode", new StyleBoxFlat() { BackgroundColor = Colors.DarkGrayInput * 0.8f, BorderWidth = 2, BorderColor = Colors.Black });


            theme.SetColor(StyleKeys.FontColor, "Label", new Vector4(1, 1, 1, 1));

            theme.SetStyleBox(StyleKeys.Normal, "Panel", new StyleBoxFlat() { BackgroundColor = new Vector4(1, 1, 1, 0.4f), BorderWidth = 0, BorderColor = new Vector4(1, 1, 1, 1), BorderRadius = Vector4.Zero });
            theme.SetStyleBox(StyleKeys.Normal, "InputField", new StyleBoxFlat() { BackgroundColor = new Vector4(1, 1, 1, 0.4f), BorderWidth = 0, BorderColor = new Vector4(1, 1, 1, 1), BorderRadius = Vector4.Zero });
            theme.SetColor(StyleKeys.FontColor, "Panel", new Vector4(0, 0, 1, 1));

            theme.SetStyleBox(StyleKeys.Normal, "SliderTrack", new StyleBoxFlat() { BackgroundColor = new Vector4(0.1f, 0.1f, 0.1f, 1), BorderWidth = 0, BorderColor = Vector4.Zero, BorderRadius = new Vector4(20) });
            theme.SetStyleBox(StyleKeys.Normal, "SliderThumb", new StyleBoxFlat() { BackgroundColor = new Vector4(1, 1, 1, 0.5f), BorderWidth = 3, BorderColor = new Vector4(0, 0, 0, 0.4f), BorderRadius = new Vector4(20) });

            theme.SetStyleBox(StyleKeys.Normal, "CheckboxOuter", new StyleBoxFlat() { BackgroundColor = new Vector4(0.1f, 0.1f, 0.1f, 1), BorderWidth = 1, BorderColor = new Vector4(1, 1, 1, 0.15f), BorderRadius = new Vector4(20) });
            theme.SetStyleBox(StyleKeys.Normal, "CheckboxInner", new StyleBoxFlat() { BackgroundColor = new Vector4(1, 1, 1, 1), BorderWidth = 0, BorderColor = Vector4.Zero, BorderRadius = new Vector4(20) });

            theme.SetStyleBox(StyleKeys.Normal, "DropdownHeader", new StyleBoxFlat() { BackgroundColor = new Vector4(0.1f, 0.1f, 0.1f, 1), BorderWidth = 1, BorderColor = new Vector4(1, 1, 1, 0.1f), BorderRadius = new Vector4(4) });
            theme.SetStyleBox(StyleKeys.Normal, "DropdownItem", new StyleBoxFlat() { BackgroundColor = new Vector4(0.1f, 0.1f, 0.1f, 0.5f), BorderWidth = 0, BorderColor = Vector4.Zero, BorderRadius = Vector4.Zero });

            theme.SetStyleBox(StyleKeys.Normal, "Button", new StyleBoxFlat() { BackgroundColor = new Vector4(0.25f, 0.25f, 0.25f, 1f), BorderWidth = 1, BorderColor = new Vector4(0, 0, 0, 0.4f), BorderRadius = new Vector4(6) });
            theme.SetStyleBox(StyleKeys.Hover, "Button", new StyleBoxFlat() { BackgroundColor = new Vector4(0.4f, 0.4f, 0.4f, 1f), BorderWidth = 1, BorderColor = new Vector4(1, 1, 1, 0.2f), BorderRadius = new Vector4(6) });
            theme.SetStyleBox(StyleKeys.Pressed, "Button", new StyleBoxFlat() { BackgroundColor = new Vector4(0.35f, 0.35f, 0.35f, 1f), BorderWidth = 1, BorderColor = new Vector4(0, 0, 0, 0.6f), BorderRadius = new Vector4(6) });

            theme.SetStyleBox(StyleKeys.Normal, "Scrollbar", new StyleBoxFlat() { BackgroundColor = new Vector4(0.1f, 0.1f, 0.1f, 1), BorderWidth = 0, BorderColor = Vector4.Zero, BorderRadius = new Vector4(4) });
            theme.SetStyleBox(StyleKeys.Normal, "ScrollbarThumb", new StyleBoxFlat() { BackgroundColor = new Vector4(0.6f, 0.6f, 0.6f, 0.6f), BorderWidth = 1, BorderColor = new Vector4(0, 0, 0, 0.4f), BorderRadius = new Vector4(4) });
            theme.SetStyleBox(StyleKeys.Hover, "ScrollbarThumb", new StyleBoxFlat() { BackgroundColor = new Vector4(0.8f, 0.8f, 0.8f, 0.8f), BorderWidth = 1, BorderColor = new Vector4(0, 0, 0, 0.4f), BorderRadius = new Vector4(4) });
            theme.SetStyleBox(StyleKeys.Pressed, "ScrollbarThumb", new StyleBoxFlat() { BackgroundColor = new Vector4(1f, 1f, 1f, 0.9f), BorderWidth = 1, BorderColor = new Vector4(0, 0, 0, 0.6f), BorderRadius = new Vector4(4) });

            theme.SetStyleBox(StyleKeys.Editing, "DragField", new StyleBoxFlat() { BackgroundColor = new Vector4(0.2f, 0.2f, 0.2f, 1), BorderWidth = 1, BorderColor = new Vector4(0, 0, 0, 0.6f), BorderRadius = new Vector4(4) });
            theme.SetStyleBox(StyleKeys.Normal, "ScrollContainer", new StyleBoxFlat() { BackgroundColor = new Vector4(0.1f, 0.1f, 0.1f, 0.6f), BorderColor = new Vector4(0, 0, 0, 0.6f), BorderRadius = new Vector4(4) });

            theme.SetTypeVariation("DropdownItem", "Button");
            theme.SetTypeVariation("DropdownHeader", "Panel");
            theme.SetTypeVariation("Dropdown", "Panel");
            theme.SetTypeVariation("Label", "Panel");
            theme.SetTypeVariation("DragField", "InputField");
            theme.SetTypeVariation("InputField", "Panel");
            theme.SetTypeVariation("ScrollContentBox", "ScrollContainer");

            return theme;
        }
    }
}
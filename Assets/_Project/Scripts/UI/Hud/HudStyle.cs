using System;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The one look shared by every HUD widget, read from <c>Hud.json</c>, so panels and buttons stay consistent.</summary>
    internal sealed class HudStyle
    {
        private readonly HudSettings _settings;

        public HudStyle(HudSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public HudSettings Settings => _settings;

        public static Color ToColor(HudColor color)
        {
            return new Color(color.R, color.G, color.B, color.A);
        }

        public VisualElement CreatePanel()
        {
            var panel = new VisualElement();
            panel.style.backgroundColor = ToColor(_settings.Palette.Panel);
            panel.style.paddingTop = _settings.PanelPaddingPixels;
            panel.style.paddingBottom = _settings.PanelPaddingPixels;
            panel.style.paddingLeft = _settings.PanelPaddingPixels;
            panel.style.paddingRight = _settings.PanelPaddingPixels;
            panel.style.marginBottom = _settings.WidgetGapPixels;
            panel.style.borderTopLeftRadius = _settings.CornerRadiusPixels;
            panel.style.borderTopRightRadius = _settings.CornerRadiusPixels;
            panel.style.borderBottomLeftRadius = _settings.CornerRadiusPixels;
            panel.style.borderBottomRightRadius = _settings.CornerRadiusPixels;
            return panel;
        }

        public Label CreateLabel(string text)
        {
            return CreateLabel(text, _settings.FontSizePixels, _settings.Palette.Text);
        }

        /// <summary>A secondary line: smaller and muted, for room lists, block details and the legend.</summary>
        public Label CreateSmallLabel(string text)
        {
            return CreateLabel(text, _settings.SmallFontSizePixels, _settings.Palette.MutedText);
        }

        public Label CreateResultLabel(string text)
        {
            return CreateLabel(text, _settings.ResultFontSizePixels, _settings.Palette.Text);
        }

        public Button CreateButton(string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.style.color = ToColor(_settings.Palette.Text);
            button.style.fontSize = _settings.FontSizePixels;
            button.style.marginTop = _settings.WidgetGapPixels;
            button.style.marginRight = _settings.WidgetGapPixels;
            button.style.backgroundColor = ToColor(_settings.Palette.Button);
            return button;
        }

        public void MarkActive(Button button, bool isActive)
        {
            button.style.backgroundColor = ToColor(isActive ? _settings.Palette.ActiveButton : _settings.Palette.Button);
        }

        public static void SetVisible(VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static Label CreateLabel(string text, int fontSizePixels, HudColor color)
        {
            var label = new Label(text);
            label.style.color = ToColor(color);
            label.style.fontSize = fontSizePixels;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.pickingMode = PickingMode.Ignore;
            return label;
        }
    }
}

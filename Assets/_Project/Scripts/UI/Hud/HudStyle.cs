using System;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// The one look shared by every HUD widget: the Frontline concept from <c>design/hud</c>. Tinted steel plates with a
    /// metal rim, dark wells for readouts and an instrument font. Colours and sizes come from <c>Hud.json</c>.
    /// </summary>
    internal sealed class HudStyle
    {
        private const float RimPixels = 1f;
        private const float RimLightShare = 0.3f;
        private const float RimShadeShare = 0.55f;
        private const float ActionEdgePixels = 4f;
        private const float ActionEdgeShadeShare = 0.4f;
        private const float WellRadiusShare = 0.5f;
        private const float PlateTilePixels = 380f;
        private const float WellPaddingPixels = 5f;
        private const float IconGapPixels = 6f;
        private const float IconSizeShare = 1.25f;
        private const string TextInputClass = "unity-base-text-field__input";
        private const string SliderTrackClass = "unity-base-slider__tracker";
        private const string SliderHandleClass = "unity-base-slider__dragger";

        private readonly HudSettings _settings;
        private readonly FontAsset _font;

        public HudStyle(HudSettings settings, HudArt art)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Art = art ?? throw new ArgumentNullException(nameof(art));
            _font = HudFont.Load(settings.FontFamily);
        }

        public HudSettings Settings => _settings;

        public HudArt Art { get; }

        public static Color ToColor(HudColor color)
        {
            return new Color(color.R, color.G, color.B, color.A);
        }

        public static void SetVisible(VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public static void SetRadius(VisualElement element, float pixels)
        {
            element.style.borderTopLeftRadius = pixels;
            element.style.borderTopRightRadius = pixels;
            element.style.borderBottomLeftRadius = pixels;
            element.style.borderBottomRightRadius = pixels;
        }

        public static void SetPadding(VisualElement element, float pixels)
        {
            element.style.paddingTop = pixels;
            element.style.paddingBottom = pixels;
            element.style.paddingLeft = pixels;
            element.style.paddingRight = pixels;
        }

        public static VisualElement CreateRow()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            return row;
        }

        public VisualElement CreatePanel()
        {
            var panel = new VisualElement();
            ApplyPlate(panel, ToColor(_settings.Palette.Panel));
            ApplyRim(panel);
            SetPadding(panel, _settings.PanelPaddingPixels);
            panel.style.marginBottom = _settings.WidgetGapPixels;
            return panel;
        }

        /// <summary>A dark sunken face, for a readout or an empty slot.</summary>
        public VisualElement CreateWell()
        {
            var well = new VisualElement { pickingMode = PickingMode.Ignore };
            well.style.backgroundColor = ToColor(_settings.Palette.Well);
            SetRadius(well, _settings.CornerRadiusPixels * WellRadiusShare);
            Color shade = ToColor(_settings.Palette.Rim) * RimShadeShare;
            SetRim(well, Color.black, shade, shade);
            return well;
        }

        /// <summary>A well holding an icon and a line of text, as wide as its content.</summary>
        public VisualElement CreateReadout(HudIcon icon, Label text)
        {
            VisualElement readout = CreateWell();
            readout.style.flexDirection = FlexDirection.Row;
            readout.style.alignItems = Align.Center;
            readout.style.marginBottom = _settings.WidgetGapPixels;
            SetPadding(readout, WellPaddingPixels);
            readout.Add(CreateIcon(icon, _settings.FontSizePixels * IconSizeShare, _settings.Palette.Value));
            text.style.flexShrink = 1f;
            readout.Add(text);
            return readout;
        }

        public VisualElement CreateIcon(HudIcon icon, float sizePixels, HudColor color)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.width = sizePixels;
            element.style.height = sizePixels;
            element.style.flexShrink = 0f;
            element.style.marginRight = IconGapPixels;
            element.style.backgroundImage = Art.Icon(icon);
            element.style.unityBackgroundImageTintColor = ToColor(color);
            return element;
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

        public PlateButton CreateButton(string text, Action onClick)
        {
            var button = new PlateButton(this, _settings.Palette.Button, onClick) { text = text };
            ApplyFont(button);
            button.style.color = ToColor(_settings.Palette.Text);
            button.style.fontSize = _settings.FontSizePixels;
            button.style.marginLeft = 0f;
            button.style.marginBottom = 0f;
            button.style.marginTop = _settings.WidgetGapPixels;
            button.style.marginRight = _settings.WidgetGapPixels;
            return button;
        }

        /// <summary>A button for something done in the world, set apart from the steel of the rest of the HUD.</summary>
        public PlateButton CreateActionButton(string text, Action onClick)
        {
            PlateButton button = CreateButton(text, onClick);
            button.SetFace(_settings.Palette.ActionButton);
            RaiseAsKey(button);
            return button;
        }

        /// <summary>Gives Unity's own text fields and sliders the same wells, rims and text.</summary>
        public void StyleField(VisualElement field)
        {
            field.style.fontSize = _settings.FontSizePixels;
            field.Query<TextElement>().ForEach(text =>
            {
                ApplyFont(text);
                text.style.color = ToColor(_settings.Palette.Text);
            });
            PaintPart(field.Q(className: TextInputClass), _settings.Palette.Well);
            PaintPart(field.Q(className: SliderTrackClass), _settings.Palette.Well);
            PaintPart(field.Q(className: SliderHandleClass), _settings.Palette.ActiveButton);
        }

        public void ApplyPlate(VisualElement element, Color color)
        {
            if (Art.Plate == null)
            {
                element.style.backgroundColor = color;
                return;
            }

            element.style.backgroundColor = Color.clear;
            element.style.backgroundImage = Art.Plate;
            element.style.unityBackgroundImageTintColor = color;
            element.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
            element.style.backgroundSize = new BackgroundSize(PlateTilePixels, Length.Auto());
        }

        // Light from above: a bright top edge and a dark bottom edge make the plate read as raised.
        public void ApplyRim(VisualElement element)
        {
            Color rim = ToColor(_settings.Palette.Rim);
            SetRadius(element, _settings.CornerRadiusPixels);
            SetRim(element, Color.Lerp(rim, Color.white, RimLightShare), rim, rim * RimShadeShare);
        }

        private static void SetRim(VisualElement element, Color top, Color sides, Color bottom)
        {
            sides.a = 1f;
            bottom.a = 1f;
            element.style.borderTopWidth = RimPixels;
            element.style.borderBottomWidth = RimPixels;
            element.style.borderLeftWidth = RimPixels;
            element.style.borderRightWidth = RimPixels;
            element.style.borderTopColor = top;
            element.style.borderLeftColor = sides;
            element.style.borderRightColor = sides;
            element.style.borderBottomColor = bottom;
        }

        private void RaiseAsKey(VisualElement element)
        {
            Color edge = ToColor(_settings.Palette.ActionButton) * ActionEdgeShadeShare;
            edge.a = 1f;
            element.style.borderBottomWidth = ActionEdgePixels;
            element.style.borderBottomColor = edge;
        }

        private void PaintPart(VisualElement part, HudColor color)
        {
            if (part == null)
            {
                return;
            }

            part.style.backgroundColor = ToColor(color);
            ApplyRim(part);
        }

        private void ApplyFont(VisualElement element)
        {
            if (_font != null)
            {
                element.style.unityFontDefinition = FontDefinition.FromSDFFont(_font);
            }
        }

        private Label CreateLabel(string text, int fontSizePixels, HudColor color)
        {
            var label = new Label(text);
            ApplyFont(label);
            label.style.color = ToColor(color);
            label.style.fontSize = fontSizePixels;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.pickingMode = PickingMode.Ignore;
            return label;
        }
    }
}

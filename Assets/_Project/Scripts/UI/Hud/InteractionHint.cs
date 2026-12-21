using System;
using Stilargo.Core.Hud;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>Next to the pointer: what clicking the thing under it does, with a ring showing how far the noise carries.</summary>
    internal sealed class InteractionHint : VisualElement
    {
        private const string RightClickPrefix = "Right-click · ";
        private const float PointerGapPixels = 18f;
        private const float MaxWidthPixels = 300f;
        private const float FlipShare = 0.6f;
        private const float FullLengthPercent = -100f;

        private readonly NoisePreview _noise;
        private readonly VisualElement _box;
        private readonly Label _click;
        private readonly Label _detail;
        private readonly HudPalette _palette;

        public InteractionHint(HudStyle style)
        {
            if (style == null)
            {
                throw new ArgumentNullException(nameof(style));
            }

            _palette = style.Settings.Palette;
            _noise = new NoisePreview(HudStyle.ToColor(_palette.Friendly));
            pickingMode = PickingMode.Ignore;
            this.style.position = Position.Absolute;
            this.style.left = this.style.top = this.style.bottom = this.style.right = 0;
            _click = style.CreateLabel(string.Empty);
            _detail = style.CreateSmallLabel(string.Empty);
            _box = style.CreatePanel();
            _box.pickingMode = PickingMode.Ignore;
            _box.style.position = Position.Absolute;
            _box.style.maxWidth = MaxWidthPixels;
            _box.Add(_click);
            _box.Add(_detail);
            Add(_noise);
            Add(_box);
            HudStyle.SetVisible(_box, false);
        }

        public void Hide()
        {
            _noise.ClearPreview();
            HudStyle.SetVisible(_box, false);
        }

        /// <summary>Names what a click does, for something that makes no noise and has nothing more to tell.</summary>
        public void ShowClick(string clickText, Vector2 pointer)
        {
            _noise.ClearPreview();
            HudStyle.SetVisible(_box, true);
            HudStyle.SetVisible(_detail, false);
            _click.text = clickText;
            _click.style.color = HudStyle.ToColor(_palette.Text);
            PlaceAt(pointer);
        }

        public void Show(IHouseInteraction interaction, Vector2 pointer, Camera camera)
        {
            HudStyle.SetVisible(_box, true);
            _click.text = interaction.ClickText;
            _click.style.color = HudStyle.ToColor(interaction.CanClick ? _palette.Text : _palette.MutedText);
            string detail = interaction.DetailText;
            HudStyle.SetVisible(_detail, detail.Length > 0);
            _detail.text = interaction.CanRightClick ? RightClickPrefix + detail : detail;
            PlaceAt(pointer);
            if (interaction.NoiseMetres > 0f)
            {
                _noise.ShowRange(camera, interaction.NoiseOrigin.ToUnity(), interaction.NoiseMetres);
                return;
            }

            _noise.ClearPreview();
        }

        // Below and right of the pointer; on the far side of the screen it flips over, so it never runs off the edge.
        private void PlaceAt(Vector2 pointer)
        {
            bool isRight = pointer.x > layout.width * FlipShare;
            bool isLow = pointer.y > layout.height * FlipShare;
            _box.style.left = pointer.x + (isRight ? -PointerGapPixels : PointerGapPixels);
            _box.style.top = pointer.y + (isLow ? -PointerGapPixels : PointerGapPixels);
            _box.style.translate = new Translate(
                Length.Percent(isRight ? FullLengthPercent : 0f),
                Length.Percent(isLow ? FullLengthPercent : 0f));
        }
    }
}

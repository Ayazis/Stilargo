using System;
using System.Collections.Generic;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Mutants;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// A "?" over a mutant that is going to look at something, fading as it loses interest, and a red "!" over one
    /// that is attacking. Icons keep a fixed size on screen and only show for mutants the player can see.
    /// </summary>
    internal sealed class MutantAlertOverlay : VisualElement
    {
        private const float IconSizePixels = 26f;
        private const int IconFontSizePixels = 24;
        private const float LowestInterestOpacity = 0.35f;
        private const string InvestigatingText = "?";
        private const string ChasingText = "!";

        private readonly IReadOnlyList<MutantAlertSource> _sources;
        private readonly UnityEngine.Camera _camera;
        private readonly Color _investigatingColor;
        private readonly Color _chasingColor;
        private readonly List<Label> _icons = new List<Label>();
        private readonly HudStyle _hudStyle;

        public MutantAlertOverlay(HudStyle hudStyle, IReadOnlyList<MutantAlertSource> sources, UnityEngine.Camera camera)
        {
            _hudStyle = hudStyle ?? throw new ArgumentNullException(nameof(hudStyle));
            _sources = sources ?? throw new ArgumentNullException(nameof(sources));
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _investigatingColor = HudStyle.ToColor(hudStyle.Settings.Palette.Value);
            _chasingColor = HudStyle.ToColor(hudStyle.Settings.Palette.Hostile);
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0f;
            style.top = 0f;
            style.right = 0f;
            style.bottom = 0f;
        }

        public void Refresh()
        {
            if (panel == null)
            {
                return;
            }

            EnsureIcons(_sources.Count);
            for (int index = 0; index < _icons.Count; index++)
            {
                if (index >= _sources.Count || !TryPlace(_icons[index], _sources[index]))
                {
                    _icons[index].style.display = DisplayStyle.None;
                }
            }
        }

        private bool TryPlace(Label icon, MutantAlertSource source)
        {
            if (!source.IsShown || _camera.WorldToViewportPoint(source.Anchor).z <= 0f)
            {
                return false;
            }

            Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(panel, source.Anchor, _camera);
            bool isChasing = source.Alert == MutantAlert.Chasing;
            icon.text = isChasing ? ChasingText : InvestigatingText;
            Color color = isChasing ? _chasingColor : _investigatingColor;
            color.a = isChasing ? 1f : Mathf.Lerp(LowestInterestOpacity, 1f, source.InterestFraction);
            icon.style.color = color;
            icon.style.display = DisplayStyle.Flex;
            icon.style.left = point.x - (IconSizePixels * 0.5f);
            icon.style.top = point.y - IconSizePixels;
            return true;
        }

        private void EnsureIcons(int count)
        {
            while (_icons.Count < count)
            {
                Label icon = _hudStyle.CreateLabel(string.Empty);
                icon.pickingMode = PickingMode.Ignore;
                icon.style.position = Position.Absolute;
                icon.style.width = IconSizePixels;
                icon.style.height = IconSizePixels;
                icon.style.fontSize = IconFontSizePixels;
                icon.style.unityFontStyleAndWeight = FontStyle.Bold;
                icon.style.unityTextAlign = TextAnchor.MiddleCenter;
                Add(icon);
                _icons.Add(icon);
            }
        }
    }
}

using System;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>A steel button that lights up under the pointer. Its face colour says whether its option is chosen.</summary>
    internal sealed class PlateButton : Button
    {
        private const float HoverBrightness = 1.35f;

        private readonly HudStyle _style;
        private HudColor _face;
        private bool _isHovered;

        public PlateButton(HudStyle style, HudColor face, Action onClick)
            : base(onClick)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _style.ApplyRim(this);
            SetFace(face);
            RegisterCallback<PointerEnterEvent>(_ => SetHovered(true));
            RegisterCallback<PointerLeaveEvent>(_ => SetHovered(false));
        }

        public void SetFace(HudColor face)
        {
            _face = face;
            Paint();
        }

        private void SetHovered(bool isHovered)
        {
            _isHovered = isHovered;
            Paint();
        }

        private void Paint()
        {
            Color color = HudStyle.ToColor(_face);
            if (_isHovered)
            {
                float alpha = color.a;
                color *= HoverBrightness;
                color.a = alpha;
            }

            _style.ApplyPlate(this, color);
        }
    }
}

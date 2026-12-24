using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Mutants;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Colours a sight cone like the alert icon over the same mutant; a calm one, which has no icon, is pale.</summary>
    public sealed class SightConeColors
    {
        private readonly Color _calm;
        private readonly Color _investigating;
        private readonly Color _chasing;

        public SightConeColors(HudPalette palette)
        {
            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }

            _calm = ToLinear(palette.MutedText);
            _investigating = ToLinear(palette.Value);
            _chasing = ToLinear(palette.Hostile);
        }

        /// <summary>In linear colour space, ready for a shader.</summary>
        public Color Of(MutantAlert alert)
        {
            return alert switch
            {
                MutantAlert.Chasing => _chasing,
                MutantAlert.Investigating => _investigating,
                _ => _calm
            };
        }

        private static Color ToLinear(HudColor color)
        {
            return new Color(color.R, color.G, color.B, color.A).linear;
        }
    }
}

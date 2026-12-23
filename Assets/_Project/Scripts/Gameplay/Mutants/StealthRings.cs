using System;
using Stilargo.Core.Mutants;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Intel;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>The sight boundary of the visible mutant under the pointer. Footsteps show as waves (<see cref="Sound.SoundWaveView"/>).</summary>
    public sealed class StealthRings : IDisposable
    {
        private const float LineWidthMetres = 0.06f;
        private const float LiftMetres = 0.09f;
        private const float FullTurnDegrees = 360f;
        private const int Rays = 120;
        private readonly GroundRings _rings;
        private readonly Vector3[] _outline = new Vector3[Rays];

        public StealthRings(Transform parent)
        {
            _rings = new GroundRings(parent, "Stealth range");
        }

        public void Show(UnitSelection selection, GameObject hovered)
        {
            _rings.Begin();
            if (hovered != null && hovered.TryGetComponent(out MutantWanderer mutant))
            {
                DrawSight(mutant, ExposureOf(selection));
            }

            _rings.End();
        }

        public void Dispose()
        {
            _rings.Dispose();
        }

        // Detection depends on the soldier who stands out most.
        private static float ExposureOf(UnitSelection selection)
        {
            float exposure = 0f;
            foreach (ISelectable unit in selection.Selected)
            {
                if (unit is Component body && body != null && body.TryGetComponent(out CombatUnit soldier))
                {
                    exposure = Mathf.Max(exposure, soldier.VisibilityMultiplier);
                }
            }

            return exposure > 0f ? exposure : 1f;
        }

        private void DrawSight(MutantWanderer mutant, float exposure)
        {
            MutantMind mind = mutant.Mind;
            var origin = mutant.transform.position.ToNumerics();
            float height = mutant.Feet.y + LiftMetres;
            for (int i = 0; i < Rays; i++)
            {
                float bearing = FullTurnDegrees * i / Rays;
                _outline[i] = mind.Senses.SightEnd(origin, bearing, exposure).ToUnity();
                _outline[i].y = height;
            }

            _rings.DrawLoop(_outline, LineWidthMetres, MutantLook.SightColor(mind));
        }
    }
}

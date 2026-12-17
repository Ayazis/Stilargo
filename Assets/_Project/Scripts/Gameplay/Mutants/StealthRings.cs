using System;
using Stilargo.Core.Mutants;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Intel;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Selected soldiers' footstep range and the visible mutant under the pointer's sight boundary.</summary>
    public sealed class StealthRings : IDisposable
    {
        private const float LineWidthMetres = 0.06f;
        private const float LiftMetres = 0.09f;
        private const float FullTurnDegrees = 360f;
        private const int Rays = 120;
        private static readonly Color FootstepColor = new Color(0.39f, 0.76f, 0.96f);
        private readonly GroundRings _rings;
        private readonly Vector3[] _outline = new Vector3[Rays];

        public StealthRings(Transform parent)
        {
            _rings = new GroundRings(parent, "Stealth range");
        }

        public void Show(UnitSelection selection, GameObject hovered)
        {
            _rings.Begin();
            float exposure = DrawFootsteps(selection);
            if (hovered != null && hovered.TryGetComponent(out MutantWanderer mutant))
            {
                DrawSight(mutant, exposure);
            }

            _rings.End();
        }

        public void Dispose()
        {
            _rings.Dispose();
        }

        private float DrawFootsteps(UnitSelection selection)
        {
            float exposure = 0f;
            foreach (ISelectable unit in selection.Selected)
            {
                if (!(unit is Component body) || body == null || !body.TryGetComponent(out CombatUnit soldier))
                {
                    continue;
                }

                exposure = Mathf.Max(exposure, soldier.VisibilityMultiplier);
                float radius = soldier.NoiseRadiusMetres;
                if (radius > 0f)
                {
                    float offset = body.GetComponent<NavMeshAgent>().baseOffset;
                    Vector3 feet = body.transform.position + Vector3.up * (LiftMetres - offset);
                    _rings.Draw(feet, radius, LineWidthMetres, FootstepColor);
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

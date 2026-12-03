using System;
using System.Collections.Generic;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Intel;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Intel
{
    /// <summary>
    /// Draws a coloured ring at the door of every building whose owner the player knows: blue for theirs, red for the
    /// rival's. Unoccupied buildings, ruins and unknown owners get no ring.
    /// </summary>
    public sealed class OwnerMarkerView : MonoBehaviour
    {
        private const float RadiusMetres = 1.4f;
        private const float WidthMetres = 0.18f;
        private const float GroundLiftMetres = 0.2f;

        private static readonly Color OwnColor = new Color(0.2f, 0.45f, 0.9f);
        private static readonly Color RivalColor = new Color(0.85f, 0.2f, 0.15f);

        private OwnershipIntel _intel;
        private IReadOnlyList<GarrisonBuilding> _buildings;
        private GroundRings _rings;

        public void Construct(OwnershipIntel intel, IReadOnlyList<GarrisonBuilding> buildings)
        {
            if (_intel != null)
            {
                throw new InvalidOperationException($"{nameof(OwnerMarkerView)} is already constructed.");
            }

            _intel = intel ?? throw new ArgumentNullException(nameof(intel));
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _rings = new GroundRings(transform, "OwnerRing");
        }

        private void LateUpdate()
        {
            if (_intel == null)
            {
                return;
            }

            _rings.Begin();
            foreach (GarrisonBuilding building in _buildings)
            {
                if (!_intel.TryGetKnownOwner(building, out KnownOwner owner) || !owner.IsStanding || owner.Owner == null)
                {
                    continue;
                }

                Color color = owner.Owner == _intel.Team ? OwnColor : RivalColor;
                _rings.Draw(building.Entrance.ToUnity() + (Vector3.up * GroundLiftMetres), RadiusMetres, WidthMetres, color);
            }

            _rings.End();
        }

        private void OnDestroy()
        {
            if (_rings != null)
            {
                _rings.Dispose();
            }
        }
    }
}

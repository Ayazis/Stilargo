using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Orders;
using Stilargo.Gameplay.Selection;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The doors and containers of the start house as things under the pointer: finds the one pointed at, keeps it for
    /// the outline and the hint, and sends clicks to it. Walls don't block pointing, because the inner walls stay up
    /// and would hide doors from the camera; what the soldiers can't see is not available anyway.
    /// </summary>
    public sealed class HouseInteractions : IWorldClickHandler, IPointerCommandHandler
    {
        private readonly List<InteractionSpot> _spots;
        private readonly float _paddingMetres;

        public HouseInteractions(IReadOnlyList<InteractionSpot> spots, float paddingMetres)
        {
            _spots = new List<InteractionSpot>(spots ?? throw new ArgumentNullException(nameof(spots)));
            _paddingMetres = paddingMetres;
        }

        public IReadOnlyList<InteractionSpot> Spots => _spots;

        /// <summary>What the pointer is over; null for nothing.</summary>
        public InteractionSpot Hovered { get; private set; }

        /// <summary>Adds something that came into the house later.</summary>
        public void Add(InteractionSpot spot)
        {
            _spots.Add(spot ?? throw new ArgumentNullException(nameof(spot)));
        }

        public bool Hover(Ray pointerRay)
        {
            Hovered = Find(pointerRay);
            return Hovered != null;
        }

        public void ClearHover()
        {
            Hovered = null;
        }

        // Also used up when the thing can't be used right now, so a click on it never deselects the soldier.
        public bool TryHandleClick(Ray pointerRay)
        {
            InteractionSpot spot = Find(pointerRay);
            if (spot == null)
            {
                return false;
            }

            if (spot.Interaction.CanClick)
            {
                spot.Interaction.Click();
            }

            return true;
        }

        public bool TryHandle(Ray pointerRay, IReadOnlyList<ISelectable> selected)
        {
            InteractionSpot spot = Find(pointerRay);
            return spot != null && spot.Interaction.TryRightClick();
        }

        private InteractionSpot Find(Ray ray)
        {
            InteractionSpot nearest = null;
            float best = float.PositiveInfinity;
            foreach (InteractionSpot spot in _spots)
            {
                if (spot.Interaction.IsAvailable && spot.TryHit(ray, _paddingMetres, out float distance) && distance < best)
                {
                    nearest = spot;
                    best = distance;
                }
            }

            return nearest == null || IsUnitInFront(ray, best) ? null : nearest;
        }

        // A soldier or mutant standing before a door is what the player means, but not the soldier who is to use it.
        private static bool IsUnitInFront(Ray ray, float distance)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit, distance))
            {
                return false;
            }

            CombatUnit unit = hit.collider.GetComponentInParent<CombatUnit>();
            return unit != null && unit.IsAlive && !(unit.TryGetComponent(out ISelectable soldier) && soldier.IsSelected);
        }
    }
}

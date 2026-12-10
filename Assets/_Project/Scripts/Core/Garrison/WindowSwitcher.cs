using System;
using System.Numerics;

namespace Stilargo.Core.Garrison
{
    /// <summary>
    /// Picks a better slot for one garrisoned unit when the nearest threat is outside its window's arc: the closest
    /// free slot in the same building that covers it (a roof covers everything). After a move it waits a cooldown.
    /// </summary>
    public sealed class WindowSwitcher
    {
        private readonly GarrisonCombatSettings _settings;
        private readonly FireArc _arc;
        private float _cooldownLeft;

        public WindowSwitcher(GarrisonCombatSettings settings, FireArc arc)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _arc = arc ?? throw new ArgumentNullException(nameof(arc));
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            _cooldownLeft = Math.Max(0f, _cooldownLeft - deltaSeconds);
        }

        /// <summary>
        /// The slot to move to so <paramref name="threat"/> is in the arc; false to stay where it is (already covered,
        /// cooling down, or no free slot covers it). Starts the cooldown when it returns a slot.
        /// </summary>
        public bool TryPick(GarrisonBuilding building, GarrisonSlot current, Vector3 threat, out GarrisonSlot better)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            if (current == null)
            {
                throw new ArgumentNullException(nameof(current));
            }

            better = null;
            if (_cooldownLeft > 0f || _arc.Covers(current, threat))
            {
                return false;
            }

            better = ClosestFreeCovering(building, current, threat);
            if (better == null)
            {
                return false;
            }

            _cooldownLeft = _settings.WindowSwitchCooldownSeconds;
            return true;
        }

        private GarrisonSlot ClosestFreeCovering(GarrisonBuilding building, GarrisonSlot current, Vector3 threat)
        {
            GarrisonSlot closest = null;
            float closestDistance = float.PositiveInfinity;
            foreach (GarrisonSlot slot in building.Slots)
            {
                if (slot.IsOccupied || !_arc.Covers(slot, threat))
                {
                    continue;
                }

                float distance = Vector3.Distance(slot.Position, current.Position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = slot;
                }
            }

            return closest;
        }
    }
}

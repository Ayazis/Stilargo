using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City;

namespace Stilargo.Core.Garrison
{
    /// <summary>
    /// A building units can enter. Free slots are handed out in list order; the generator lists roof slots
    /// first because rooftops give the best range and sight, then windows from the ground storey up.
    /// </summary>
    public sealed class GarrisonBuilding
    {
        private readonly List<GarrisonSlot> _slots;

        public GarrisonBuilding(Plot plot, IReadOnlyList<GarrisonSlot> slots, Vector3 entrance)
        {
            if (slots == null)
            {
                throw new ArgumentNullException(nameof(slots));
            }

            if (slots.Any(slot => slot == null))
            {
                throw new ArgumentException("Slots must not contain null.", nameof(slots));
            }

            Plot = plot ?? throw new ArgumentNullException(nameof(plot));
            _slots = slots.ToList();
            Entrance = entrance;
        }

        public event Action<GarrisonSlot> SlotOccupied;

        public event Action<GarrisonSlot> SlotReleased;

        public Plot Plot { get; }

        public IReadOnlyList<GarrisonSlot> Slots => _slots;

        /// <summary>Road cell centre (Y = 0) a unit walks to before entering.</summary>
        public Vector3 Entrance { get; }

        public bool HasFreeSlot => FirstFreeSlot() != null;

        // Plain loops in this class: HUD, capture and intel code ask every building about its slots every frame.
        public int OccupiedCount
        {
            get
            {
                int count = 0;
                foreach (GarrisonSlot slot in _slots)
                {
                    if (slot.IsOccupied)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// Puts the occupant in the first free slot; false when the building is full.
        /// Throws when the occupant already holds a slot here, since that is a caller bug.
        /// </summary>
        public bool TryOccupy(object occupant, out GarrisonSlot slot)
        {
            if (Contains(occupant))
            {
                throw new InvalidOperationException("Occupant already holds a slot in this building.");
            }

            slot = FirstFreeSlot();
            if (slot == null)
            {
                return false;
            }

            slot.Occupy(occupant);
            SlotOccupied?.Invoke(slot);
            return true;
        }

        /// <summary>
        /// Moves an occupant to another slot of this building, e.g. a window facing the enemy; false when it holds
        /// no slot here or the target is taken. Throws for a slot of another building, since that is a caller bug.
        /// </summary>
        public bool TryMove(object occupant, GarrisonSlot target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (!_slots.Contains(target))
            {
                throw new ArgumentException("The slot belongs to another building.", nameof(target));
            }

            if (target.IsOccupied || !TryGetSlotOf(occupant, out GarrisonSlot current))
            {
                return false;
            }

            current.Vacate();
            SlotReleased?.Invoke(current);
            target.Occupy(occupant);
            SlotOccupied?.Invoke(target);
            return true;
        }

        public bool Release(object occupant)
        {
            if (!TryGetSlotOf(occupant, out GarrisonSlot slot))
            {
                return false;
            }

            slot.Vacate();
            SlotReleased?.Invoke(slot);
            return true;
        }

        public bool Contains(object occupant)
        {
            return TryGetSlotOf(occupant, out _);
        }

        public bool TryGetSlotOf(object occupant, out GarrisonSlot slot)
        {
            if (occupant == null)
            {
                throw new ArgumentNullException(nameof(occupant));
            }

            foreach (GarrisonSlot candidate in _slots)
            {
                if (ReferenceEquals(candidate.Occupant, occupant))
                {
                    slot = candidate;
                    return true;
                }
            }

            slot = null;
            return false;
        }

        private GarrisonSlot FirstFreeSlot()
        {
            foreach (GarrisonSlot slot in _slots)
            {
                if (!slot.IsOccupied)
                {
                    return slot;
                }
            }

            return null;
        }
    }
}

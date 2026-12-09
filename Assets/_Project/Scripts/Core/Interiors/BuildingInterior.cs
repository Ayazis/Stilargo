using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Interiors
{
    /// <summary>
    /// A building's floors from the ground up, and its rooms in search order (ground floor first, then up the
    /// stairs). Rooms, not objects, are the unit of play.
    /// </summary>
    public sealed class BuildingInterior
    {
        private readonly Dictionary<GarrisonSlot, InteriorFloor> _floorBySlot = new Dictionary<GarrisonSlot, InteriorFloor>();
        private readonly Dictionary<GarrisonSlot, InteriorRoom> _roomBySlot = new Dictionary<GarrisonSlot, InteriorRoom>();

        public BuildingInterior(IReadOnlyList<InteriorFloor> floors)
        {
            if (floors == null || floors.Any(floor => floor == null))
            {
                throw new ArgumentException("Floors must be given and not contain null.", nameof(floors));
            }

            Floors = floors.ToList();
            Rooms = Floors.SelectMany(floor => floor.Rooms).ToList();
            if (Rooms.Count == 0)
            {
                throw new ArgumentException("A building has at least one room.", nameof(floors));
            }

            IndexSlots();
        }

        public IReadOnlyList<InteriorFloor> Floors { get; }

        /// <summary>Every room in search order.</summary>
        public IReadOnlyList<InteriorRoom> Rooms { get; }

        public int RoomCount => Rooms.Count;

        public bool TryGetFloorOf(GarrisonSlot slot, out InteriorFloor floor)
        {
            return _floorBySlot.TryGetValue(slot ?? throw new ArgumentNullException(nameof(slot)), out floor);
        }

        /// <summary>The room a slot looks out of; roof slots have none.</summary>
        public bool TryGetRoomOf(GarrisonSlot slot, out InteriorRoom room)
        {
            return _roomBySlot.TryGetValue(slot ?? throw new ArgumentNullException(nameof(slot)), out room);
        }

        private void IndexSlots()
        {
            foreach (InteriorFloor floor in Floors)
            {
                foreach (GarrisonSlot slot in floor.Slots)
                {
                    _floorBySlot[slot] = floor;
                }

                foreach (InteriorRoom room in floor.Rooms)
                {
                    foreach (GarrisonSlot slot in room.Slots)
                    {
                        _roomBySlot[slot] = room;
                    }
                }
            }
        }
    }
}

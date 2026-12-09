using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Interiors
{
    /// <summary>
    /// One floor of a building: its rooms in search order and every garrison slot on it. A roof floor has no rooms;
    /// its slots stand in the open.
    /// </summary>
    public sealed class InteriorFloor
    {
        public InteriorFloor(FloorLabel label, IReadOnlyList<InteriorRoom> rooms, IReadOnlyList<GarrisonSlot> openSlots)
        {
            if (rooms == null || rooms.Any(room => room == null))
            {
                throw new ArgumentException("Rooms must be given and not contain null.", nameof(rooms));
            }

            if (openSlots == null || openSlots.Any(slot => slot == null))
            {
                throw new ArgumentException("Open slots must be given and not contain null.", nameof(openSlots));
            }

            Kind = label.Kind;
            Name = label.Name;
            Rooms = rooms.ToList();
            Slots = rooms.SelectMany(room => room.Slots).Concat(openSlots).ToList();
        }

        public FloorKind Kind { get; }

        public string Name { get; }

        public IReadOnlyList<InteriorRoom> Rooms { get; }

        public IReadOnlyList<GarrisonSlot> Slots { get; }
    }
}

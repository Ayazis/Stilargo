using System;
using System.Collections.Generic;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Interiors
{
    /// <summary>One room: the unit of searching and of garrisoning. Holds the window slots that look out of it.</summary>
    public sealed class InteriorRoom
    {
        private readonly List<GarrisonSlot> _slots = new List<GarrisonSlot>();

        public InteriorRoom(RoomKind kind)
        {
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
        }

        public RoomKind Kind { get; }

        public IReadOnlyList<GarrisonSlot> Slots => _slots;

        internal void Add(GarrisonSlot slot)
        {
            _slots.Add(slot);
        }
    }
}

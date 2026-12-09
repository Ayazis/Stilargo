using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Interiors
{
    /// <summary>The kinds of a floor's first rooms in search order; any further rooms are of the fill kind.</summary>
    public sealed class FloorPlan
    {
        public FloorPlan(IReadOnlyList<string> firstRooms, string fillRoom)
        {
            if (firstRooms == null || firstRooms.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("First rooms must be given and name a room kind each.", nameof(firstRooms));
            }

            if (string.IsNullOrWhiteSpace(fillRoom))
            {
                throw new ArgumentException("A floor plan needs a fill room kind.", nameof(fillRoom));
            }

            FirstRooms = firstRooms.ToList();
            FillRoom = fillRoom;
        }

        public IReadOnlyList<string> FirstRooms { get; }

        public string FillRoom { get; }

        public IEnumerable<string> KindIds => FirstRooms.Append(FillRoom);

        /// <summary>The kind id of the room at <paramref name="index"/> on this floor.</summary>
        public string KindAt(int index)
        {
            return index < FirstRooms.Count ? FirstRooms[index] : FillRoom;
        }
    }
}

using System.Collections.Generic;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>The result of splitting a floor: the room rectangles and the interior wall lines between them.</summary>
    public sealed class RoomSplit
    {
        public RoomSplit(IReadOnlyList<GridRect> rooms, IReadOnlyList<WallLine> walls)
        {
            Rooms = rooms;
            Walls = walls;
        }

        public IReadOnlyList<GridRect> Rooms { get; }

        /// <summary>One line per split; each joins the two halves it divides and so gets exactly one door.</summary>
        public IReadOnlyList<WallLine> Walls { get; }
    }
}

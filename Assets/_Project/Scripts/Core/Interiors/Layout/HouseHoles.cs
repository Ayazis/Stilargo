using System;
using System.Collections.Generic;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Where the start house is broken open: holes in its walls, and in its upper floors.</summary>
    public sealed class HouseHoles
    {
        private readonly Dictionary<WallPiece, List<WallHole>> _walls = new Dictionary<WallPiece, List<WallHole>>();
        private readonly Dictionary<int, List<FloorArea>> _floors = new Dictionary<int, List<FloorArea>>();

        public void AddTo(WallPiece wall, IEnumerable<WallHole> holes)
        {
            if (wall == null || holes == null)
            {
                throw new ArgumentNullException(wall == null ? nameof(wall) : nameof(holes));
            }

            ListOf(_walls, wall).AddRange(holes);
        }

        /// <summary>A hole from storey <paramref name="floor"/> down to the one below.</summary>
        public void AddTo(int floor, FloorArea hole)
        {
            if (floor < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(floor), floor, "There is only earth below the ground floor.");
            }

            ListOf(_floors, floor).Add(hole);
        }

        public IReadOnlyList<WallHole> In(WallPiece wall)
        {
            return _walls.TryGetValue(wall, out List<WallHole> holes) ? holes : (IReadOnlyList<WallHole>)Array.Empty<WallHole>();
        }

        public IReadOnlyList<FloorArea> InFloor(int floor)
        {
            return _floors.TryGetValue(floor, out List<FloorArea> holes) ? holes : (IReadOnlyList<FloorArea>)Array.Empty<FloorArea>();
        }

        private static List<TItem> ListOf<TKey, TItem>(Dictionary<TKey, List<TItem>> lists, TKey key)
        {
            if (!lists.TryGetValue(key, out List<TItem> list))
            {
                list = new List<TItem>();
                lists.Add(key, list);
            }

            return list;
        }
    }
}

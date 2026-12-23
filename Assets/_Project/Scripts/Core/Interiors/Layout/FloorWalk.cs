using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Where the middle of a character can be on one storey, on a grid of half layout cells, with the real width of
    /// characters, walls and what stands in the rooms. Tells whether holes in the floor would cut a part off.
    /// </summary>
    public sealed class FloorWalk
    {
        // The NavMesh agent is 0.5 m in radius; the rest makes up for the coarseness of the NavMesh.
        private const float ClearanceMetres = 0.55f;
        private const float HalfWallMetres = 0.1f;
        private const int StepsPerCell = 2;

        // A corner behind a hole that is smaller than this is no loss, when nobody has to be there: three quarters of a square metre.
        private const int CrumbSteps = 12;
        private const int Nowhere = -1;

        private static readonly (int X, int Y)[] Ways = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        private readonly GridRect _house;
        private readonly int _width;
        private readonly int _depth;
        private readonly float _clearanceCells;
        private readonly int[] _regions;
        private readonly List<int> _spots;

        /// <param name="floor">The storey, with its walls, furniture and stairs.</param>
        /// <param name="inRooms">What else blocks the way, and the spots people must be able to reach; both in layout cells.</param>
        /// <param name="cellMetres">Size of a layout cell.</param>
        public FloorWalk(FloorLayout floor, (IReadOnlyList<FloorArea> Obstacles, IReadOnlyList<(float East, float North)> Spots) inRooms, float cellMetres)
        {
            if (floor == null)
            {
                throw new ArgumentNullException(nameof(floor));
            }

            _house = floor.Footprint;
            _width = (_house.Width * StepsPerCell) + 1;
            _depth = (_house.Height * StepsPerCell) + 1;
            _clearanceCells = ClearanceMetres / cellMetres;
            _regions = Regions(Free(floor, inRooms.Obstacles, HalfWallMetres / cellMetres));
            _spots = inRooms.Spots.Select(spot => NearestFree(spot)).Where(spot => spot != Nowhere).Distinct().ToList();
        }

        /// <summary>Whether people can still get everywhere, but for the holes themselves and small corners behind them.</summary>
        public bool StaysWholeWith(IReadOnlyList<FloorArea> holes)
        {
            var isFree = new bool[_regions.Length];
            for (int place = 0; place < isFree.Length; place++)
            {
                isFree[place] = _regions[place] != Nowhere && !holes.Any(hole => hole.Holds(EastOf(place), NorthOf(place), _clearanceCells));
            }

            if (_spots.Any(spot => !isFree[spot]))
            {
                return false;
            }

            int[] parts = Regions(isFree);
            var sizes = parts.Where(part => part != Nowhere).GroupBy(part => part).ToDictionary(part => part.Key, part => part.Count());
            var largest = new Dictionary<int, int>();
            for (int place = 0; place < parts.Length; place++)
            {
                if (parts[place] != Nowhere && (!largest.TryGetValue(_regions[place], out int part) || sizes[parts[place]] > sizes[part]))
                {
                    largest[_regions[place]] = parts[place];
                }
            }

            bool isSpotCutOff = _spots.Any(spot => parts[spot] != largest[_regions[spot]]);
            return !isSpotCutOff && sizes.All(part => part.Value < CrumbSteps || largest.ContainsValue(part.Key));
        }

        private bool[] Free(FloorLayout floor, IReadOnlyList<FloorArea> obstacles, float halfWall)
        {
            WallLine[] walls = floor.Walls.Where(wall => wall.BlocksMovement).Select(wall => wall.Line).ToArray();
            IEnumerable<GridRect> stairs = new[] { floor.StairsUp, floor.StairsDown }.Where(flight => flight != null).Select(flight => flight.Area);
            FloorArea[] blocks = floor.Furniture.Select(piece => piece.Area).Concat(stairs)
                .Select(area => new FloorArea((area.Min.X, area.Min.Y), (area.XMax, area.YMax)))
                .Concat(obstacles).ToArray();
            var isFree = new bool[_width * _depth];
            for (int place = 0; place < isFree.Length; place++)
            {
                float east = EastOf(place);
                float north = NorthOf(place);
                isFree[place] = !blocks.Any(block => block.Holds(east, north, _clearanceCells))
                    && !walls.Any(wall => WallArea(wall).Holds(east, north, _clearanceCells + halfWall));
            }

            return isFree;
        }

        private static FloorArea WallArea(WallLine wall)
        {
            return new FloorArea((wall.Start.X, wall.Start.Y), (wall.End.X, wall.End.Y));
        }

        // Numbers the places that hang together; Nowhere for the ones that aren't free.
        private int[] Regions(bool[] isFree)
        {
            var regions = new int[isFree.Length];
            Array.Fill(regions, Nowhere);
            var pending = new Queue<int>();
            for (int start = 0; start < isFree.Length; start++)
            {
                if (!isFree[start] || regions[start] != Nowhere)
                {
                    continue;
                }

                regions[start] = start;
                pending.Enqueue(start);
                while (pending.Count > 0)
                {
                    int at = pending.Dequeue();
                    foreach ((int x, int y) in Ways)
                    {
                        int next = Neighbour(at, x, y);
                        if (next != Nowhere && isFree[next] && regions[next] == Nowhere)
                        {
                            regions[next] = start;
                            pending.Enqueue(next);
                        }
                    }
                }
            }

            return regions;
        }

        private int Neighbour(int place, int x, int y)
        {
            int column = (place % _width) + x;
            int row = (place / _width) + y;
            return column >= 0 && column < _width && row >= 0 && row < _depth ? (row * _width) + column : Nowhere;
        }

        // A spot right beside a cupboard is reached from as close as people can come to it.
        private int NearestFree((float East, float North) spot)
        {
            const float reachCells = 1.5f;
            int nearest = Nowhere;
            float best = reachCells * reachCells;
            for (int place = 0; place < _regions.Length; place++)
            {
                float east = EastOf(place) - spot.East;
                float north = NorthOf(place) - spot.North;
                float distance = (east * east) + (north * north);
                if (_regions[place] != Nowhere && distance < best)
                {
                    best = distance;
                    nearest = place;
                }
            }

            return nearest;
        }

        private float EastOf(int place)
        {
            return _house.Min.X + ((place % _width) / (float)StepsPerCell);
        }

        private float NorthOf(int place)
        {
            return _house.Min.Y + ((place / _width) / (float)StepsPerCell);
        }
    }
}

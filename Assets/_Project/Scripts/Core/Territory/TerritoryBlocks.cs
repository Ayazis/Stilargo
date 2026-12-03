using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Territory
{
    /// <summary>
    /// The town's blocks as territory: which buildings stand in each block and which blocks face each other across a
    /// street. A building outside every block (a lone farm) counts as a block of its own. Immutable.
    /// </summary>
    public sealed class TerritoryBlocks
    {
        private readonly List<GridRect> _areas;
        private readonly List<List<GarrisonBuilding>> _buildings = new List<List<GarrisonBuilding>>();
        private readonly List<List<int>> _neighbours = new List<List<int>>();
        private readonly Dictionary<GarrisonBuilding, int> _blockOfBuilding = new Dictionary<GarrisonBuilding, int>();
        private readonly int _townBlockCount;

        /// <param name="linkGapCells">Blocks link when at most this many cells of street lie between them.</param>
        public TerritoryBlocks(IReadOnlyList<GridRect> blocks, IReadOnlyList<GarrisonBuilding> buildings, int linkGapCells)
        {
            if (blocks == null)
            {
                throw new ArgumentNullException(nameof(blocks));
            }

            if (buildings == null)
            {
                throw new ArgumentNullException(nameof(buildings));
            }

            if (linkGapCells < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(linkGapCells), linkGapCells, "Must be zero or more.");
            }

            _areas = blocks.ToList();
            _townBlockCount = _areas.Count;
            for (int block = 0; block < _townBlockCount; block++)
            {
                _buildings.Add(new List<GarrisonBuilding>());
            }

            foreach (GarrisonBuilding building in buildings)
            {
                Place(building);
            }

            LinkNeighbours(linkGapCells);
        }

        public int Count => _areas.Count;

        public GridRect AreaOf(int block)
        {
            return _areas[block];
        }

        public int BlockOf(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            if (!_blockOfBuilding.TryGetValue(building, out int block))
            {
                throw new ArgumentException("The building is not part of the town's territory.", nameof(building));
            }

            return block;
        }

        /// <summary>False for the block of its own that a building outside every town block gets.</summary>
        public bool IsTownBlock(int block)
        {
            return block < _townBlockCount;
        }

        /// <summary>
        /// True when the building fills a corner of its town block, so it faces a crossing. A building outside every
        /// block stands alone and has no corner.
        /// </summary>
        public bool IsOnCorner(GarrisonBuilding building)
        {
            int block = BlockOf(building);
            if (!IsTownBlock(block))
            {
                return false;
            }

            GridRect area = _areas[block];
            GridRect plot = building.Plot.Area;
            bool touchesWestOrEast = plot.Min.X == area.Min.X || plot.XMax == area.XMax;
            bool touchesSouthOrNorth = plot.Min.Y == area.Min.Y || plot.YMax == area.YMax;
            return touchesWestOrEast && touchesSouthOrNorth;
        }

        public IReadOnlyList<GarrisonBuilding> BuildingsIn(int block)
        {
            return _buildings[block];
        }

        public IReadOnlyList<int> NeighboursOf(int block)
        {
            return _neighbours[block];
        }

        private void Place(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentException("Buildings must not contain null.", nameof(building));
            }

            int block = _areas.FindIndex(area => area.Overlaps(building.Plot.Area));
            if (block < 0)
            {
                block = _areas.Count;
                _areas.Add(building.Plot.Area);
                _buildings.Add(new List<GarrisonBuilding>());
            }

            _buildings[block].Add(building);
            _blockOfBuilding.Add(building, block);
        }

        private void LinkNeighbours(int linkGapCells)
        {
            for (int block = 0; block < _areas.Count; block++)
            {
                _neighbours.Add(new List<int>());
            }

            for (int first = 0; first < _areas.Count; first++)
            {
                for (int second = first + 1; second < _areas.Count; second++)
                {
                    if (FaceEachOther(_areas[first], _areas[second], linkGapCells))
                    {
                        _neighbours[first].Add(second);
                        _neighbours[second].Add(first);
                    }
                }
            }
        }

        // Blocks face each other when they share a stretch along one axis and only a street lies between them, so
        // blocks diagonally across a crossing do not link.
        private static bool FaceEachOther(GridRect first, GridRect second, int linkGapCells)
        {
            int gapX = Gap(first.Min.X, first.XMax, second.Min.X, second.XMax);
            int gapY = Gap(first.Min.Y, first.YMax, second.Min.Y, second.YMax);
            bool sharesAStretch = gapX == 0 || gapY == 0;
            return sharesAStretch && gapX <= linkGapCells && gapY <= linkGapCells;
        }

        private static int Gap(int firstMin, int firstMax, int secondMin, int secondMax)
        {
            return Math.Max(0, Math.Max(secondMin - firstMax, firstMin - secondMax));
        }
    }
}

using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// The ground a side has explored so far, in blocks of a few metres: enough to know where there is anything to see
    /// and how far it goes on. Explored ground stays explored, so blocks are only added.
    /// </summary>
    internal sealed class ExploredGround
    {
        // Half a block across the diagonal, the soft edge of the fog and the canal's bed below the streets.
        private const float MarginMetres = 8f;

        private const int CellsPerBlock = 8;
        private const float Half = 0.5f;

        private readonly bool[] _isExplored;
        private readonly int _columns;
        private readonly int _rows;
        private readonly float _blockMetres;
        private readonly List<Vector3> _middles = new List<Vector3>();

        public ExploredGround(int widthCells, int heightCells, float cellMetres)
        {
            _columns = ((widthCells - 1) / CellsPerBlock) + 1;
            _rows = ((heightCells - 1) / CellsPerBlock) + 1;
            _blockMetres = CellsPerBlock * cellMetres;
            _isExplored = new bool[_columns * _rows];
        }

        /// <summary>Counts the block a cell lies in as explored.</summary>
        public void Add(int cellX, int cellY)
        {
            AddBlock(cellX / CellsPerBlock, cellY / CellsPerBlock);
        }

        /// <summary>Counts everything between two corners as explored, as far as it lies on the map.</summary>
        public void AddBetween(WorldPoint low, WorldPoint high)
        {
            for (int row = ToBlock(low.Z); row <= ToBlock(high.Z); row++)
            {
                for (int column = ToBlock(low.X); column <= ToBlock(high.X); column++)
                {
                    if (IsOnMap(column, row))
                    {
                        AddBlock(column, row);
                    }
                }
            }
        }

        /// <summary>Whether the block round a point is explored; false off the map.</summary>
        public bool IsExploredAround(WorldPoint point)
        {
            int column = ToBlock(point.X);
            int row = ToBlock(point.Z);
            return IsOnMap(column, row) && _isExplored[(row * _columns) + column];
        }

        /// <summary>
        /// How far along <paramref name="forward"/> explored ground reaches, seen from <paramref name="eye"/> above it and
        /// looking down; zero when all of it lies behind.
        /// </summary>
        public float FarthestDepth(Vector3 eye, Vector3 forward)
        {
            float farthest = 0f;
            foreach (Vector3 middle in _middles)
            {
                float depth = Vector3.Dot(middle - eye, forward) + MarginMetres;
                if (depth > farthest)
                {
                    farthest = depth;
                }
            }

            return farthest;
        }

        private void AddBlock(int column, int row)
        {
            int index = (row * _columns) + column;
            if (_isExplored[index])
            {
                return;
            }

            _isExplored[index] = true;
            _middles.Add(new Vector3((column + Half) * _blockMetres, 0f, (row + Half) * _blockMetres));
        }

        private int ToBlock(float metres)
        {
            return (int)System.MathF.Floor(metres / _blockMetres);
        }

        private bool IsOnMap(int column, int row)
        {
            return column >= 0 && column < _columns && row >= 0 && row < _rows;
        }
    }
}

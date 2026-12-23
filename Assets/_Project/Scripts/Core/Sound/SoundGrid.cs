using System;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>The cells round one sound, on every storey, with an index for each.</summary>
    internal readonly struct SoundGrid
    {
        private const float HalfCell = 0.5f;

        // Room for the source not being in the middle of its cell, and for the cells the range ends in.
        private const int MarginCells = 2;

        private readonly ISoundSpace _space;
        private readonly int _minX;
        private readonly int _minZ;
        private readonly int _size;

        public SoundGrid(ISoundSpace space, Vector3 source, float radiusMetres, float cellMetres)
        {
            _space = space;
            CellMetres = cellMetres;
            int reach = (int)MathF.Ceiling(radiusMetres / cellMetres) + MarginCells;
            _size = (reach * 2) + 1;
            _minX = (int)MathF.Floor((source.X - space.GridOrigin.X) / cellMetres) - reach;
            _minZ = (int)MathF.Floor((source.Z - space.GridOrigin.Z) / cellMetres) - reach;
        }

        public float CellMetres { get; }

        public int CellCount => _size * _size * _space.StoreyCount;

        /// <summary>The cell a point is in, or -1 outside the grid.</summary>
        public int IndexOf(Vector3 point)
        {
            int x = (int)MathF.Floor((point.X - _space.GridOrigin.X) / CellMetres) - _minX;
            int z = (int)MathF.Floor((point.Z - _space.GridOrigin.Z) / CellMetres) - _minZ;
            return IsInside(x, z) ? ToIndex(x, z, _space.StoreyAt(point)) : -1;
        }

        /// <summary>The cell a number of columns and rows away on the same storey, or -1 outside the grid.</summary>
        public int Neighbour(int index, int columns, int rows)
        {
            int x = (index % _size) + columns;
            int z = (index / _size % _size) + rows;
            return IsInside(x, z) ? ToIndex(x, z, StoreyOf(index)) : -1;
        }

        /// <summary>The cell right above or below, or -1 where there is no such storey.</summary>
        public int OnStorey(int index, int storey)
        {
            int cellsPerStorey = _size * _size;
            return storey >= 0 && storey < _space.StoreyCount ? (index % cellsPerStorey) + (storey * cellsPerStorey) : -1;
        }

        public int StoreyOf(int index)
        {
            return index / (_size * _size);
        }

        public Vector3 CentreOf(int index)
        {
            float x = _minX + (index % _size) + HalfCell;
            float z = _minZ + (index / _size % _size) + HalfCell;
            return new Vector3(
                _space.GridOrigin.X + (x * CellMetres),
                _space.HeightOf(StoreyOf(index)),
                _space.GridOrigin.Z + (z * CellMetres));
        }

        private bool IsInside(int x, int z)
        {
            return x >= 0 && x < _size && z >= 0 && z < _size;
        }

        private int ToIndex(int x, int z, int storey)
        {
            return (((storey * _size) + z) * _size) + x;
        }
    }
}

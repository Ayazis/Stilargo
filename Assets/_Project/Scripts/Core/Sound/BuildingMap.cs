using System;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// Where buildings taller than someone's ears stand, one flag per cell of the fog's grid. A spreading sound asks for
    /// hundreds of thousands of points, so each answer is a single look in an array.
    /// </summary>
    internal sealed class BuildingMap
    {
        private readonly bool[] _isBuilt;
        private readonly int _width;
        private readonly int _height;
        private readonly float _cellMetres;

        /// <param name="isBuiltAt">Asked once for the middle of every cell.</param>
        public BuildingMap(int width, int height, float cellMetres, Func<Vector3, bool> isBuiltAt)
        {
            const float Half = 0.5f;
            _width = width;
            _height = height;
            _cellMetres = cellMetres;
            _isBuilt = new bool[width * height];
            for (int index = 0; index < _isBuilt.Length; index++)
            {
                _isBuilt[index] = isBuiltAt(new Vector3((index % width + Half) * cellMetres, 0f, (index / width + Half) * cellMetres));
            }
        }

        /// <summary>False off the map.</summary>
        public bool IsBuiltAt(Vector3 point)
        {
            float x = point.X / _cellMetres;
            float y = point.Z / _cellMetres;
            return x >= 0f && y >= 0f && x < _width && y < _height && _isBuilt[((int)y * _width) + (int)x];
        }
    }
}

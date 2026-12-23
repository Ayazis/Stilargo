using System;

namespace Stilargo.Core.City
{
    /// <summary>Open ground round a house where no street tree may stand, so no crown hides it from the camera.</summary>
    public sealed class TreeClearing
    {
        private const float Half = 0.5f;

        private readonly GroundRect _house;
        private readonly float _clearMetres;

        public TreeClearing(GroundRect house, float clearMetres)
        {
            if (!(clearMetres >= 0f) || float.IsInfinity(clearMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(clearMetres), clearMetres, "Must be zero or more.");
            }

            _house = house;
            _clearMetres = clearMetres;
        }

        /// <summary>False for a tree whose cell is too close to the house; every other prop stays.</summary>
        public bool Allows(StreetProp prop, float cellSize)
        {
            if (prop.Kind != StreetPropKind.Tree)
            {
                return true;
            }

            float east = DistanceOutside((prop.Cell.X + Half) * cellSize, _house.MinX, _house.MaxX);
            float north = DistanceOutside((prop.Cell.Y + Half) * cellSize, _house.MinZ, _house.MaxZ);
            return (east * east) + (north * north) >= _clearMetres * _clearMetres;
        }

        private static float DistanceOutside(float value, float min, float max)
        {
            return Math.Max(0f, Math.Max(min - value, value - max));
        }
    }
}

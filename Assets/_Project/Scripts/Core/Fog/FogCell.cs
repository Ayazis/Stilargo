using System;

namespace Stilargo.Core.Fog
{
    /// <summary>A cell of a fog grid; it may lie outside the grid, e.g. under a source that stands off the map.</summary>
    public readonly struct FogCell : IEquatable<FogCell>
    {
        public FogCell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }

        public bool Equals(FogCell other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is FogCell other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (X * 397) ^ Y;
        }
    }
}

using System;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// A straight stretch of grid line between cells. A line along X at y = k separates cell rows k-1 and k; a line
    /// along Y at x = k separates cell columns k-1 and k. <see cref="Start"/> is the corner it begins at.
    /// </summary>
    public readonly struct WallLine : IEquatable<WallLine>
    {
        public WallLine(GridPosition start, int length, WallAxis axis)
        {
            if (length < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(length), length, "A wall line is at least one cell long.");
            }

            Start = start;
            Length = length;
            Axis = axis;
        }

        public GridPosition Start { get; }

        public int Length { get; }

        public WallAxis Axis { get; }

        /// <summary>The corner where the line ends.</summary>
        public GridPosition End => Axis == WallAxis.AlongX
            ? new GridPosition(Start.X + Length, Start.Y)
            : new GridPosition(Start.X, Start.Y + Length);

        /// <summary>The part of this line from <paramref name="offset"/> cells in, <paramref name="length"/> cells long.</summary>
        public WallLine Part(int offset, int length)
        {
            if (offset < 0 || offset + length > Length)
            {
                throw new ArgumentOutOfRangeException(nameof(offset), offset, $"Part {offset}+{length} is outside a line of {Length}.");
            }

            return new WallLine(CornerAt(offset), length, Axis);
        }

        /// <summary>The grid corner <paramref name="offset"/> cells along the line.</summary>
        public GridPosition CornerAt(int offset)
        {
            return Axis == WallAxis.AlongX
                ? new GridPosition(Start.X + offset, Start.Y)
                : new GridPosition(Start.X, Start.Y + offset);
        }

        /// <summary>True when the step between two neighbouring cells crosses this line.</summary>
        public bool Separates(GridPosition from, GridPosition to)
        {
            if (Axis == WallAxis.AlongX)
            {
                bool crossesRow = from.X == to.X && Math.Max(from.Y, to.Y) == Start.Y && Math.Abs(from.Y - to.Y) == 1;
                return crossesRow && from.X >= Start.X && from.X < Start.X + Length;
            }

            bool crossesColumn = from.Y == to.Y && Math.Max(from.X, to.X) == Start.X && Math.Abs(from.X - to.X) == 1;
            return crossesColumn && from.Y >= Start.Y && from.Y < Start.Y + Length;
        }

        /// <summary>True when the first cell on either side of the line belongs to <paramref name="room"/>.</summary>
        public bool Borders(GridRect room)
        {
            var before = Axis == WallAxis.AlongX ? new GridPosition(Start.X, Start.Y - 1) : new GridPosition(Start.X - 1, Start.Y);
            return room.Contains(Start) || room.Contains(before);
        }

        /// <summary>
        /// The offset along this line where <paramref name="corner"/> lies strictly between its ends, or -1 when it
        /// does not lie on the line's inside.
        /// </summary>
        public int InnerOffsetOf(GridPosition corner)
        {
            int offset = Axis == WallAxis.AlongX ? corner.X - Start.X : corner.Y - Start.Y;
            bool isOnLine = Axis == WallAxis.AlongX ? corner.Y == Start.Y : corner.X == Start.X;
            return isOnLine && offset > 0 && offset < Length ? offset : -1;
        }

        public bool Equals(WallLine other)
        {
            return Start == other.Start && Length == other.Length && Axis == other.Axis;
        }

        public override bool Equals(object obj)
        {
            return obj is WallLine other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Start, Length, Axis);
        }

        public override string ToString()
        {
            return $"{Axis} from {Start}, {Length} long";
        }
    }
}

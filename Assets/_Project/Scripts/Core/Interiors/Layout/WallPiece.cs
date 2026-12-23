using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// One stretch of wall of a single kind. Exterior pieces know which side of the house they face, so a camera
    /// cutaway can lower the ones turned towards it.
    /// </summary>
    public sealed class WallPiece
    {
        public WallPiece(WallLine line, WallPieceKind kind)
        {
            Line = line;
            Kind = kind;
        }

        public WallLine Line { get; }

        public WallPieceKind Kind { get; }

        public bool IsExterior { get; private set; }

        /// <summary>The side of the house an exterior piece faces; meaningless for interior pieces.</summary>
        public Facing Outward { get; private set; }

        /// <summary>The way the front of its models looks: out of the house, or north or east for an inner wall.</summary>
        public Facing Front => IsExterior ? Outward : Line.Axis == WallAxis.AlongX ? Facing.North : Facing.East;

        /// <summary>Whether the line starts at the left end, seen from the front.</summary>
        public bool IsStartAtLeft => Front == Facing.South || Front == Facing.East;

        /// <summary>Doorways can be walked through; solid walls and windows cannot.</summary>
        public bool BlocksMovement => Kind != WallPieceKind.Door;

        /// <summary>Only solid wall blocks sight; doorways and windows can be seen through.</summary>
        public bool BlocksSight => Kind == WallPieceKind.Solid;

        public WallPiece Exterior(Facing outward)
        {
            IsExterior = true;
            Outward = outward;
            return this;
        }
    }
}

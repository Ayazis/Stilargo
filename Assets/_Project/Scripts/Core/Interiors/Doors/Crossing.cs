using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Something shut that a walk can lead through: where to stand on either side, and what getting through costs.</summary>
    public readonly struct Crossing
    {
        /// <param name="metres">How many metres of walking it counts as.</param>
        public Crossing(Vector3 oneSide, Vector3 otherSide, float metres)
        {
            OneSide = oneSide;
            OtherSide = otherSide;
            Metres = metres;
        }

        public Vector3 OneSide { get; }

        public Vector3 OtherSide { get; }

        public float Metres { get; }
    }
}

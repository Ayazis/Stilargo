using System;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// Peeking round an outside corner of a house: the soldier kneels by the wall they are at, just short of the corner,
    /// and looks out along the other one.
    /// </summary>
    public sealed class CornerPeek : IPeekPlace
    {
        private const float ShortOfCornerMetres = 0.4f;

        // Far enough off both walls to lie clearly outside.
        private const float SeenFromMetres = 0.3f;

        private readonly Vector3 _firstOutward;
        private readonly Vector3 _secondOutward;

        /// <param name="centre">The corner at ground level.</param>
        /// <param name="firstOutward">Straight away from one of its walls.</param>
        /// <param name="secondOutward">Straight away from the other.</param>
        public CornerPeek(Vector3 centre, Vector3 firstOutward, Vector3 secondOutward)
        {
            if (MathF.Abs(Vector3.Dot(firstOutward, secondOutward)) > 0.001f)
            {
                throw new ArgumentException("The walls of a corner stand square to each other.", nameof(secondOutward));
            }

            Centre = centre;
            _firstOutward = Vector3.Normalize(firstOutward);
            _secondOutward = Vector3.Normalize(secondOutward);
        }

        public int Floor => 0;

        public Vector3 Centre { get; }

        public bool CanPeek => true;

        // Leaning out: any closer, and the view would start in the fog cell the house itself is in.
        public float EyeAheadMetres => 0.5f;

        public Vector3 KneelingSpot(Vector3 point, float standOffMetres)
        {
            (Vector3 own, Vector3 other) = WallsFrom(point);
            return Centre + (own * standOffMetres) - (other * ShortOfCornerMetres);
        }

        public Vector3 AheadFrom(Vector3 point)
        {
            (Vector3 own, Vector3 other) = WallsFrom(point);
            return Vector3.Normalize(other - own);
        }

        public bool IsSeen(Func<Vector3, bool> isVisible)
        {
            return isVisible(Centre + ((_firstOutward + _secondOutward) * SeenFromMetres));
        }

        // Someone stands at the wall they are furthest out from.
        private (Vector3 Own, Vector3 Other) WallsFrom(Vector3 point)
        {
            Vector3 from = point - Centre;
            return Vector3.Dot(from, _firstOutward) >= Vector3.Dot(from, _secondOutward)
                ? (_firstOutward, _secondOutward)
                : (_secondOutward, _firstOutward);
        }
    }
}

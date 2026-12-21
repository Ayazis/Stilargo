using System;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// Where a door stands in the world: the middle of its doorway at floor level, and the direction across the
    /// wall. For an outside door that direction points out of the house.
    /// </summary>
    public readonly struct DoorSpot
    {
        // Far enough off the wall line to lie clearly on one side of it.
        private const float FaceDistanceMetres = 0.3f;

        public DoorSpot(Vector3 centre, Vector3 across)
        {
            Centre = centre;
            Across = Vector3.Normalize(new Vector3(across.X, 0f, across.Z));
        }

        public Vector3 Centre { get; }

        public Vector3 Across { get; }

        /// <summary>+1 on the side <see cref="Across"/> points to (outside, for an outside door), -1 on the other.</summary>
        public float SideOf(Vector3 point)
        {
            return Vector3.Dot(point - Centre, Across) > 0f ? 1f : -1f;
        }

        /// <summary>A point in front of the doorway on the same side as <paramref name="point"/>.</summary>
        public Vector3 InFrontOn(Vector3 point, float distanceMetres)
        {
            return Centre + (Across * (SideOf(point) * distanceMetres));
        }

        /// <summary>
        /// Whether either face of the door is in sight. The doorway's own middle lies on the wall line, so sight would
        /// count it as part of one side only and miss a shut door seen from the other.
        /// </summary>
        public bool IsSeen(Func<Vector3, bool> isVisible)
        {
            return isVisible(Centre + (Across * FaceDistanceMetres)) || isVisible(Centre - (Across * FaceDistanceMetres));
        }

        public float GroundDistanceTo(Vector3 point)
        {
            return Vector2.Distance(new Vector2(Centre.X, Centre.Z), new Vector2(point.X, point.Z));
        }
    }
}

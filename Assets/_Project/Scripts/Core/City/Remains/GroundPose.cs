using System;

namespace Stilargo.Core.City.Remains
{
    /// <summary>A point on the ground in metres (city corner at the origin) and a compass yaw (0 = north, clockwise).</summary>
    public readonly struct GroundPose
    {
        public GroundPose(float x, float z, float yawDegrees)
        {
            X = x;
            Z = z;
            YawDegrees = yawDegrees;
            HeightMetres = 0f;
        }

        private GroundPose(GroundPose basis, float heightMetres)
            : this(basis.X, basis.Z, basis.YawDegrees)
        {
            HeightMetres = heightMetres;
        }

        public float X { get; }

        public float Z { get; }

        public float YawDegrees { get; }

        /// <summary>Above the street; for what stands on a roof.</summary>
        public float HeightMetres { get; }

        public GroundPose RaisedTo(float heightMetres)
        {
            return new GroundPose(this, heightMetres);
        }

        public float DistanceTo(GroundPose other)
        {
            return MathF.Sqrt(((X - other.X) * (X - other.X)) + ((Z - other.Z) * (Z - other.Z)));
        }

        /// <summary>How far the point is from the nearest edge of <paramref name="area"/>; 0 inside it.</summary>
        public float DistanceTo(GroundRect area)
        {
            float east = MathF.Max(0f, MathF.Max(area.MinX - X, X - area.MaxX));
            float north = MathF.Max(0f, MathF.Max(area.MinZ - Z, Z - area.MaxZ));
            return MathF.Sqrt((east * east) + (north * north));
        }
    }
}

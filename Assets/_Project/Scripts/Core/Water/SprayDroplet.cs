using System.Numerics;

namespace Stilargo.Core.Water
{
    /// <summary>One drop thrown up by a splash, and where it falls back in.</summary>
    public readonly struct SprayDroplet
    {
        public SprayDroplet(Vector3 velocity, float fallSeconds)
        {
            Velocity = velocity;
            FallSeconds = fallSeconds;
        }

        public Vector3 Velocity { get; }

        /// <summary>Time until it is back at the height it left.</summary>
        public float FallSeconds { get; }

        /// <summary>From where it left to where it falls back, on the level.</summary>
        public Vector2 Reach => new Vector2(Velocity.X, Velocity.Z) * FallSeconds;
    }
}

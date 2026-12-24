using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>A lamp that shines one way, as a cone that is brightest inside and fades towards its edge.</summary>
    public sealed class SpotBeam
    {
        public const float MaxConeDegrees = 170f;

        public SpotBeam(LampLight lamp, float coneDegrees, float innerConeShare)
        {
            Lamp = lamp ?? throw new ArgumentNullException(nameof(lamp));
            if (!(coneDegrees > 0f) || coneDegrees > MaxConeDegrees)
            {
                throw new ArgumentOutOfRangeException(nameof(coneDegrees), coneDegrees, $"Must be above 0 and at most {MaxConeDegrees}.");
            }

            if (!(innerConeShare >= 0f) || innerConeShare > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(innerConeShare), innerConeShare, "Must be between 0 and 1.");
            }

            ConeDegrees = coneDegrees;
            InnerConeShare = innerConeShare;
        }

        public LampLight Lamp { get; }

        /// <summary>The whole width of the cone; nothing outside it is lit.</summary>
        public float ConeDegrees { get; }

        /// <summary>The share of the cone that is fully bright.</summary>
        public float InnerConeShare { get; }

        /// <summary>The same lamp with its cone opened or closed to another width.</summary>
        public SpotBeam WithCone(float coneDegrees)
        {
            return new SpotBeam(Lamp, coneDegrees, InnerConeShare);
        }
    }
}

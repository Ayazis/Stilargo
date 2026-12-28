using System;

namespace Stilargo.Core.Boats
{
    /// <summary>
    /// One moment of rowing. The blades go in ahead of the rower's back, are pulled through the water towards the stern and
    /// come back through the air.
    /// </summary>
    public readonly struct OarStroke
    {
        private const float SecondsPerStroke = 2.4f;

        /// <summary>The share of a stroke that the blades are in the water.</summary>
        private const float PullShare = 0.42f;
        private const float CatchDegrees = 38f;
        private const float FinishDegrees = -18f;
        private const float InWaterDegrees = -22f;
        private const float InAirDegrees = -6f;
        private const float DipShare = 0.12f;
        private const float ReachForwardDegrees = 24f;
        private const float LeanBackDegrees = -10f;

        private OarStroke(float pulled, float inWater)
        {
            InWater = inWater;
            SweepDegrees = CatchDegrees + ((FinishDegrees - CatchDegrees) * pulled);
            LiftDegrees = InAirDegrees + ((InWaterDegrees - InAirDegrees) * inWater);
            LeanDegrees = ReachForwardDegrees + ((LeanBackDegrees - ReachForwardDegrees) * pulled);
        }

        /// <summary>0 with the blades in the air, 1 with them in the water.</summary>
        public float InWater { get; }

        /// <summary>How far the blades point towards the bow; negative is towards the stern.</summary>
        public float SweepDegrees { get; }

        /// <summary>How far the blades point up; negative is down.</summary>
        public float LiftDegrees { get; }

        /// <summary>How far the rower leans forward; negative is back.</summary>
        public float LeanDegrees { get; }

        /// <param name="seconds">Since the first stroke.</param>
        public static OarStroke At(float seconds)
        {
            float phase = (seconds / SecondsPerStroke) % 1f;
            bool isPulling = phase < PullShare;
            float pulled = isPulling ? Eased(phase / PullShare) : 1f - Eased((phase - PullShare) / (1f - PullShare));
            float inWater = isPulling
                ? Math.Min(Eased(phase / DipShare), Eased((PullShare - phase) / DipShare))
                : 0f;
            return new OarStroke(pulled, inWater);
        }

        private static float Eased(float share)
        {
            float clamped = Math.Clamp(share, 0f, 1f);
            return clamped * clamped * (3f - (2f * clamped));
        }
    }
}

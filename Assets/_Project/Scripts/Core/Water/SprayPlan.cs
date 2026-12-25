using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Water
{
    /// <summary>The drops of a splash: a crown leaning outwards with a few faster, steeper ones in the middle.</summary>
    public static class SprayPlan
    {
        public const float GravityMetresPerSecondSquared = 9.81f;
        private const float FlattestDegrees = 52f;
        private const float SteepestDegrees = 84f;
        private const float SlowestShare = 0.35f;
        private const float RadiansPerDegree = MathF.PI / 180f;

        public static IReadOnlyList<SprayDroplet> For(SplashSettings splash, Random random)
        {
            if (splash == null || random == null)
            {
                throw new ArgumentNullException(splash == null ? nameof(splash) : nameof(random));
            }

            var droplets = new List<SprayDroplet>(splash.Droplets);
            for (int index = 0; index < splash.Droplets; index++)
            {
                float steepness = (float)random.NextDouble();
                float climb = Between(FlattestDegrees, SteepestDegrees, steepness) * RadiansPerDegree;
                float heading = (float)random.NextDouble() * 2f * MathF.PI;
                // The steepest drops are the fastest, so the middle of the crown stands highest.
                float share = Between(SlowestShare, 1f, (float)random.NextDouble() * (0.5f + (0.5f * steepness)));
                float speed = splash.SpraySpeedMetresPerSecond * share;
                float outwards = MathF.Cos(climb) * speed;
                var velocity = new Vector3(MathF.Cos(heading) * outwards, MathF.Sin(climb) * speed, MathF.Sin(heading) * outwards);
                droplets.Add(new SprayDroplet(velocity, 2f * velocity.Y / GravityMetresPerSecondSquared));
            }

            return droplets;
        }

        private static float Between(float from, float to, float share)
        {
            return from + ((to - from) * share);
        }
    }
}

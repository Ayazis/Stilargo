using System;

namespace Stilargo.Core.Camera
{
    /// <summary>
    /// Tilting the camera keeps its distance to the point it looks at, so tilting down to the horizon does not also
    /// zoom out. The camera then comes down as it flattens, instead of sliding back at the same height.
    /// </summary>
    public static class TiltDistance
    {
        private const float DegreesToRadians = MathF.PI / 180f;

        /// <summary>The height that keeps the camera as far from its focus at <paramref name="newPitchDegrees"/> as it was at <paramref name="oldPitchDegrees"/>.</summary>
        public static float HeightAfterTilt(float height, float oldPitchDegrees, float newPitchDegrees)
        {
            float oldSine = MathF.Sin(oldPitchDegrees * DegreesToRadians);
            if (!(oldSine > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(oldPitchDegrees), oldPitchDegrees, "The camera must look down.");
            }

            float distance = height / oldSine;
            return distance * MathF.Sin(newPitchDegrees * DegreesToRadians);
        }
    }
}

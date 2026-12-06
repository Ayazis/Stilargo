using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// One camera view of a photo tour: the camera looks at a point on the map (world x = east, z = north) from
    /// <see cref="HeightMetres"/>, tilted down by <see cref="PitchDegrees"/> and facing <see cref="YawDegrees"/>
    /// (0 looks north, 90 east).
    /// </summary>
    public sealed class PhotoPose
    {
        private const float MaxPitchDegrees = 90f;

        public PhotoPose(string name, float focusEastMetres, float focusNorthMetres, float heightMetres, float pitchDegrees,
            float yawDegrees)
        {
            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException($"Pose name '{name}' must be a usable file name.", nameof(name));
            }

            RequireFinite(focusEastMetres, nameof(focusEastMetres));
            RequireFinite(focusNorthMetres, nameof(focusNorthMetres));
            RequireFinite(yawDegrees, nameof(yawDegrees));
            if (!(heightMetres > 0f) || float.IsInfinity(heightMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(heightMetres), heightMetres, "Must be above zero.");
            }

            if (!(pitchDegrees > 0f) || pitchDegrees > MaxPitchDegrees)
            {
                throw new ArgumentOutOfRangeException(nameof(pitchDegrees), pitchDegrees, "Must be above 0 and at most 90 degrees, so the camera sees the ground.");
            }

            Name = name;
            FocusEastMetres = focusEastMetres;
            FocusNorthMetres = focusNorthMetres;
            HeightMetres = heightMetres;
            PitchDegrees = pitchDegrees;
            YawDegrees = yawDegrees;
        }

        /// <summary>The screenshot's file name, without extension.</summary>
        public string Name { get; }

        public float FocusEastMetres { get; }

        public float FocusNorthMetres { get; }

        public float HeightMetres { get; }

        public float PitchDegrees { get; }

        public float YawDegrees { get; }

        private static void RequireFinite(float value, string name)
        {
            if (!float.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a finite number.");
            }
        }
    }
}

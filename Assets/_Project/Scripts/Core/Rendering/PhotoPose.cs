using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// One camera view of a photo tour: the camera looks at a point on the map (world x = east, z = north) from
    /// <see cref="HeightMetres"/> above it, tilted down by <see cref="PitchDegrees"/> and facing
    /// <see cref="YawDegrees"/> (0 looks north, 90 east). The point is on the ground unless
    /// <see cref="WithFocusHeight"/> raises it.
    /// </summary>
    public sealed class PhotoPose : IPhotoShot
    {
        private const float MaxPitchDegrees = 90f;

        public PhotoPose(string name, float focusEastMetres, float focusNorthMetres, float heightMetres, float pitchDegrees,
            float yawDegrees)
        {
            RequireName(name);
            RequireFinite(focusEastMetres, nameof(focusEastMetres));
            RequireFinite(focusNorthMetres, nameof(focusNorthMetres));
            RequireFinite(yawDegrees, nameof(yawDegrees));
            RequireCamera(heightMetres, pitchDegrees);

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

        /// <summary>How far the camera stands above the focus point.</summary>
        public float HeightMetres { get; }

        /// <summary>How far the focus point is above the ground, e.g. the middle of a facade.</summary>
        public float FocusHeightMetres { get; private set; }

        /// <summary>The same pose looking at a point raised above the ground; the camera rises with it.</summary>
        public PhotoPose WithFocusHeight(float focusHeightMetres)
        {
            if (!(focusHeightMetres >= 0f) || float.IsInfinity(focusHeightMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(focusHeightMetres), focusHeightMetres, "Must be zero or more.");
            }

            FocusHeightMetres = focusHeightMetres;
            return this;
        }

        public float PitchDegrees { get; }

        public float YawDegrees { get; }

        /// <summary>Throws unless <paramref name="name"/> can be a screenshot file name.</summary>
        public static void RequireName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException($"Pose name '{name}' must be a usable file name.", nameof(name));
            }
        }

        /// <summary>Throws unless the camera stands above the ground and is tilted down onto it.</summary>
        public static void RequireCamera(float heightMetres, float pitchDegrees)
        {
            if (!(heightMetres > 0f) || float.IsInfinity(heightMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(heightMetres), heightMetres, "Must be above zero.");
            }

            if (!(pitchDegrees > 0f) || pitchDegrees > MaxPitchDegrees)
            {
                throw new ArgumentOutOfRangeException(nameof(pitchDegrees), pitchDegrees, "Must be above 0 and at most 90 degrees, so the camera sees the ground.");
            }
        }

        /// <summary>A fixed pose stands where it says, whatever the town.</summary>
        public PhotoPose PoseIn(City.CityLayout layout)
        {
            return this;
        }

        private static void RequireFinite(float value, string name)
        {
            if (!float.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a finite number.");
            }
        }
    }
}

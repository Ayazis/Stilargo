using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// How much of the evening's own light is left while the view is inside a dark house, so that a flashlight matters.
    /// </summary>
    public sealed class HouseDarkness
    {
        public const float DefaultAmbientShare = 0.32f;
        public const float DefaultWindowLightShare = 0.6f;

        public HouseDarkness(float ambientShare, float windowLightShare)
        {
            RequireShare(ambientShare, nameof(ambientShare));
            RequireShare(windowLightShare, nameof(windowLightShare));
            AmbientShare = ambientShare;
            WindowLightShare = windowLightShare;
        }

        public static HouseDarkness Default { get; } = new HouseDarkness(DefaultAmbientShare, DefaultWindowLightShare);

        /// <summary>The share of the evening's sky light that still reaches surfaces.</summary>
        public float AmbientShare { get; }

        /// <summary>The share of the soft light that still falls through each window.</summary>
        public float WindowLightShare { get; }

        private static void RequireShare(float share, string name)
        {
            if (!(share >= 0f) || share > 1f)
            {
                throw new ArgumentOutOfRangeException(name, share, "Must be between 0 and 1.");
            }
        }
    }
}

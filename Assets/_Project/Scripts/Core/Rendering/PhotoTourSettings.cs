using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// A scripted set of screenshots for reviewing the look of a build (<c>PhotoTour.json</c>). It only runs when the
    /// exe is started with an output folder; the game then quits after the last picture.
    /// </summary>
    public sealed class PhotoTourSettings
    {
        public const float DefaultWarmupSeconds = 20f;
        public const float DefaultSettleSeconds = 2f;
        public const bool DefaultIsFogLifted = true;

        private PhotoTourSettings()
        {
            Poses = Array.Empty<PhotoPose>();
            WarmupSeconds = DefaultWarmupSeconds;
            SettleSeconds = DefaultSettleSeconds;
        }

        private PhotoTourSettings(PhotoTourSettings basis, bool isFogLifted)
        {
            OutputFolder = basis.OutputFolder;
            WarmupSeconds = basis.WarmupSeconds;
            SettleSeconds = basis.SettleSeconds;
            Poses = basis.Poses;
            IsFogLifted = isFogLifted;
        }

        public PhotoTourSettings(string outputFolder, float warmupSeconds, float settleSeconds, IEnumerable<PhotoPose> poses)
        {
            if (string.IsNullOrWhiteSpace(outputFolder))
            {
                throw new ArgumentException("An output folder is required.", nameof(outputFolder));
            }

            if (!(warmupSeconds >= 0f) || float.IsInfinity(warmupSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(warmupSeconds), warmupSeconds, "Must be zero or more.");
            }

            if (!(settleSeconds > 0f) || float.IsInfinity(settleSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(settleSeconds), settleSeconds, "Must be above zero, so exposure and anti-aliasing settle.");
            }

            PhotoPose[] list = (poses ?? throw new ArgumentNullException(nameof(poses))).ToArray();
            if (list.Length == 0 || list.Any(pose => pose == null))
            {
                throw new ArgumentException("At least one pose is required, and none may be missing.", nameof(poses));
            }

            if (list.Select(pose => pose.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Length)
            {
                throw new ArgumentException("Pose names must be unique: each names a screenshot file.", nameof(poses));
            }

            OutputFolder = outputFolder;
            WarmupSeconds = warmupSeconds;
            SettleSeconds = settleSeconds;
            Poses = list;
        }

        /// <summary>No tour: the normal game.</summary>
        public static PhotoTourSettings Off { get; } = new PhotoTourSettings();

        public bool IsRequested => OutputFolder != null;

        public string OutputFolder { get; }

        /// <summary>Time after loading before the first picture, so streaming, exposure and the fog have settled.</summary>
        public float WarmupSeconds { get; }

        /// <summary>Time at each pose before its picture, for temporal anti-aliasing and exposure.</summary>
        public float SettleSeconds { get; }

        public IReadOnlyList<PhotoPose> Poses { get; }

        /// <summary>True when the player's fog of war is lifted for the tour, so the whole town shows.</summary>
        public bool IsFogLifted { get; }

        /// <summary>The same tour with the fog of war lifted, or kept.</summary>
        public PhotoTourSettings WithFogLifted(bool isFogLifted)
        {
            return new PhotoTourSettings(this, isFogLifted);
        }
    }
}

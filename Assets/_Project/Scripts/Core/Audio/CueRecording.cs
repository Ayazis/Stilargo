using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Stilargo.Core.Audio
{
    /// <summary>
    /// The recorded takes for one cue, as paths relative to <c>StreamingAssets/Audio</c>. Close takes play near the
    /// listener; distant takes, if any, take over far away. One take is picked at random each time.
    /// </summary>
    public sealed class CueRecording
    {
        private static readonly string[] SupportedExtensions = { ".ogg", ".wav" };

        public CueRecording(SoundCue cue, float volume, IReadOnlyList<string> closeFiles, IReadOnlyList<string> distantFiles)
        {
            if (!(volume >= 0f && volume <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(volume), volume, $"Volume of {cue} must be in [0, 1].");
            }

            if (closeFiles == null || closeFiles.Count == 0)
            {
                throw new ArgumentException($"{cue} needs at least one close recording.", nameof(closeFiles));
            }

            Cue = cue;
            Volume = volume;
            CloseFiles = RequireFiles(cue, closeFiles);
            DistantFiles = RequireFiles(cue, distantFiles ?? Array.Empty<string>());
        }

        public SoundCue Cue { get; }

        /// <summary>Scales the recordings so they sit well next to each other; multiplied with the channel volume.</summary>
        public float Volume { get; }

        public IReadOnlyList<string> CloseFiles { get; }

        public IReadOnlyList<string> DistantFiles { get; }

        /// <summary>How far a quiet sound such as a footstep carries; 0 means as far as any world sound.</summary>
        public float AudibleMetres { get; private set; }

        public CueRecording WithAudibleRange(float metres)
        {
            if (!(metres >= 0f) || float.IsInfinity(metres))
            {
                throw new ArgumentOutOfRangeException(nameof(metres), metres, $"Audible range of {Cue} must be zero or more.");
            }

            AudibleMetres = metres;
            return this;
        }

        private static IReadOnlyList<string> RequireFiles(SoundCue cue, IReadOnlyList<string> files)
        {
            foreach (string file in files)
            {
                if (string.IsNullOrWhiteSpace(file))
                {
                    throw new ArgumentException($"{cue} lists an empty file name.");
                }

                if (Path.IsPathRooted(file) || file.Contains(".."))
                {
                    throw new ArgumentException($"{cue} file '{file}' must be a path inside StreamingAssets/Audio.");
                }

                string extension = Path.GetExtension(file).ToLowerInvariant();
                if (!SupportedExtensions.Contains(extension))
                {
                    throw new ArgumentException($"{cue} file '{file}' must be .ogg or .wav.");
                }
            }

            return files.ToList();
        }
    }
}

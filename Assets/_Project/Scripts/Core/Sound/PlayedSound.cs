using System;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>A recording that starts playing somewhere in the world.</summary>
    public readonly struct PlayedSound
    {
        public PlayedSound(Vector3 point, LoudnessTrack loudness)
        {
            Point = point;
            Loudness = loudness ?? throw new ArgumentNullException(nameof(loudness));
        }

        public Vector3 Point { get; }

        public LoudnessTrack Loudness { get; }
    }
}

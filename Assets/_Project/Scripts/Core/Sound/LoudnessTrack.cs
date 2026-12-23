using System;

namespace Stilargo.Core.Sound
{
    /// <summary>How loud a sound is from moment to moment, 0 to 1, so its wave can be drawn for as long as it is heard.</summary>
    public sealed class LoudnessTrack
    {
        public const int StepCount = 64;
        public const float StepSeconds = 1f / 12f;

        // Quieter than this share of the loudest moment counts as silence, such as the tail of a recording.
        private const float SilentFraction = 0.05f;

        private static readonly float[] PulseSteps = { 1f, 0.7f, 0.35f, 0.1f };

        private readonly float[] _steps = new float[StepCount];

        /// <summary>The loudness at every step; shaders read it as it is.</summary>
        public float[] Steps => _steps;

        /// <summary>When the last sound in it has died away.</summary>
        public float Seconds { get; private set; }

        /// <summary>A short thud, for a noise without a recording of its own.</summary>
        public static LoudnessTrack Pulse()
        {
            var track = new LoudnessTrack();
            PulseSteps.CopyTo(track._steps, 0);
            track.Seconds = PulseSteps.Length * StepSeconds;
            return track;
        }

        /// <param name="samples">The channels interleaved.</param>
        /// <param name="samplesPerSecond">Of all channels together.</param>
        public static LoudnessTrack Measure(float[] samples, int samplesPerSecond)
        {
            if (samples == null)
            {
                throw new ArgumentNullException(nameof(samples));
            }

            if (samplesPerSecond <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(samplesPerSecond), samplesPerSecond, "Must be positive.");
            }

            var track = new LoudnessTrack();
            float loudest = 0f;
            for (int step = 0; step < StepCount; step++)
            {
                int start = (int)(step * StepSeconds * samplesPerSecond);
                int end = Math.Min(samples.Length, (int)((step + 1) * StepSeconds * samplesPerSecond));
                track._steps[step] = Level(samples, start, end);
                loudest = Math.Max(loudest, track._steps[step]);
            }

            track.Normalise(loudest);
            return track;
        }

        /// <summary>Adds another sound that starts <paramref name="startSeconds"/> in; what runs past the end is lost.</summary>
        public void Mix(LoudnessTrack other, float startSeconds)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            int offset = Math.Max(0, (int)MathF.Round(startSeconds / StepSeconds));
            for (int step = offset; step < StepCount; step++)
            {
                _steps[step] = Math.Max(_steps[step], other._steps[step - offset]);
            }

            Seconds = Math.Max(Seconds, Math.Min(StepCount * StepSeconds, (offset * StepSeconds) + other.Seconds));
        }

        public void Clear()
        {
            Array.Clear(_steps, 0, StepCount);
            Seconds = 0f;
        }

        private static float Level(float[] samples, int start, int end)
        {
            float sum = 0f;
            for (int i = start; i < end; i++)
            {
                sum += samples[i] * samples[i];
            }

            return end > start ? MathF.Sqrt(sum / (end - start)) : 0f;
        }

        // The ear hears a tenth of the pressure as far more than a tenth as loud, so the quiet parts are lifted.
        private void Normalise(float loudest)
        {
            for (int step = 0; step < StepCount && loudest > 0f; step++)
            {
                float share = _steps[step] / loudest;
                _steps[step] = share < SilentFraction ? 0f : MathF.Sqrt(share);
                if (share >= SilentFraction)
                {
                    Seconds = (step + 1) * StepSeconds;
                }
            }
        }
    }
}

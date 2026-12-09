using System;
using System.Collections.Generic;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Frame times collected over a stretch of frames (a photo tour shot settling), summarised as the mean and a high
    /// percentile, the numbers a frame budget is judged by.
    /// </summary>
    public sealed class FrameTimeStats
    {
        private const float MillisecondsPerSecond = 1000f;

        private readonly List<float> _milliseconds = new List<float>();

        public int Count => _milliseconds.Count;

        public void Add(float frameSeconds)
        {
            if (!(frameSeconds > 0f) || float.IsInfinity(frameSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(frameSeconds), frameSeconds, "A frame takes a positive, finite time.");
            }

            _milliseconds.Add(frameSeconds * MillisecondsPerSecond);
        }

        public float MeanMilliseconds
        {
            get
            {
                RequireFrames();
                float total = 0f;
                foreach (float frame in _milliseconds)
                {
                    total += frame;
                }

                return total / _milliseconds.Count;
            }
        }

        /// <summary>The frame time <paramref name="share"/> (0-1) of the frames stayed within (nearest rank).</summary>
        public float PercentileMilliseconds(float share)
        {
            if (!(share > 0f && share <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(share), share, "Must be above 0 and at most 1.");
            }

            RequireFrames();
            var sorted = new List<float>(_milliseconds);
            sorted.Sort();
            int rank = (int)Math.Ceiling(share * sorted.Count) - 1;
            return sorted[Math.Max(0, rank)];
        }

        private void RequireFrames()
        {
            if (_milliseconds.Count == 0)
            {
                throw new InvalidOperationException("No frames were added.");
            }
        }
    }
}

using System;

namespace Stilargo.Core.Hud
{
    /// <summary>Maps a slider's whole steps to values, evenly spaced or, for wide ranges such as lux, by equal ratios.</summary>
    public sealed class SliderScale
    {
        private readonly float _min;
        private readonly float _max;
        private readonly bool _isByRatio;

        private SliderScale(float min, float max, int stepCount, bool isByRatio)
        {
            if (!(max > min))
            {
                throw new ArgumentException($"The highest value {max} must be above the lowest {min}.", nameof(max));
            }

            if (stepCount < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(stepCount), stepCount, "A scale needs at least two steps.");
            }

            _min = min;
            _max = max;
            StepCount = stepCount;
            _isByRatio = isByRatio;
        }

        public int StepCount { get; }

        public static SliderScale Even(float min, float max, float stepSize)
        {
            return new SliderScale(min, max, (int)Math.Round((max - min) / stepSize) + 1, false);
        }

        public static SliderScale ByRatio(float min, float max, int stepCount)
        {
            if (!(min > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(min), min, "Must be above zero.");
            }

            return new SliderScale(min, max, stepCount, true);
        }

        public float ValueAt(int step)
        {
            double share = (double)step / (StepCount - 1);
            double value = _isByRatio ? _min * Math.Pow(_max / _min, share) : _min + ((_max - _min) * share);
            return Math.Max(_min, Math.Min(_max, (float)value));
        }

        /// <summary>The step nearest to <paramref name="value"/>; values off the scale go to its ends.</summary>
        public int StepOf(float value)
        {
            float inRange = Math.Max(_min, Math.Min(_max, value));
            double share = _isByRatio ? Math.Log(inRange / _min) / Math.Log(_max / _min) : (inRange - _min) / (_max - _min);
            return (int)Math.Round(share * (StepCount - 1));
        }
    }
}

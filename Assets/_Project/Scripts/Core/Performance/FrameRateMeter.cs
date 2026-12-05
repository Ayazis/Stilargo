using System;

namespace Stilargo.Core.Performance
{
    /// <summary>Collects frame durations and reports the frame rate once per refresh interval.</summary>
    public sealed class FrameRateMeter
    {
        private const float MillisecondsPerSecond = 1000f;

        private readonly float _refreshIntervalSeconds;
        private float _elapsedSeconds;
        private float _worstSeconds;
        private int _frameCount;

        public FrameRateMeter(PerformanceSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _refreshIntervalSeconds = settings.RefreshIntervalSeconds;
        }

        /// <summary>The last completed interval; all zero until the first one ends.</summary>
        public FrameRateSample Latest { get; private set; }

        /// <summary>Adds one frame. True when it completed an interval and <see cref="Latest"/> changed.</summary>
        public bool AddFrame(float durationSeconds)
        {
            if (durationSeconds <= 0f)
            {
                return false;
            }

            _frameCount++;
            _elapsedSeconds += durationSeconds;
            _worstSeconds = Math.Max(_worstSeconds, durationSeconds);
            if (_elapsedSeconds < _refreshIntervalSeconds)
            {
                return false;
            }

            Latest = new FrameRateSample(
                _frameCount / _elapsedSeconds,
                _elapsedSeconds / _frameCount * MillisecondsPerSecond,
                _worstSeconds * MillisecondsPerSecond);
            _frameCount = 0;
            _elapsedSeconds = 0f;
            _worstSeconds = 0f;
            return true;
        }
    }
}

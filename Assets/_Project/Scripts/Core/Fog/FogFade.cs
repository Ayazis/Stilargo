using System;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// Fades each new fog state in over one refresh interval. A late refresh leaves the previous fade complete.
    /// </summary>
    public sealed class FogFade
    {
        private readonly float _durationSeconds;
        private double _startSeconds;
        private bool _hasState;
        private bool _isFading;

        public FogFade(float durationSeconds)
        {
            _durationSeconds = durationSeconds;
        }

        /// <summary>A new fog state arrived at <paramref name="nowSeconds"/>; the fade towards it starts over.</summary>
        public void Restart(double nowSeconds)
        {
            _isFading = _hasState && nowSeconds > _startSeconds;
            _startSeconds = nowSeconds;
            _hasState = true;
        }

        /// <summary>0 shows the previous state, 1 the newest; the first state shows at once.</summary>
        public float FractionAt(double nowSeconds)
        {
            if (!_isFading)
            {
                return 1f;
            }

            return (float)Math.Min(1d, Math.Max(0d, (nowSeconds - _startSeconds) / _durationSeconds));
        }
    }
}

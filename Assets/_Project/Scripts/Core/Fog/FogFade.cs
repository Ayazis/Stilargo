using System;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// How far the fog overlay has faded from the previous fog state to the newest one. Each new state fades in over
    /// as long as the one before it took to arrive, so the fade ends about when the next refresh lands and revealed
    /// ground glides along with the units instead of jumping a cell at every refresh.
    /// </summary>
    public sealed class FogFade
    {
        private bool _hasStarted;
        private float _startSeconds;
        private float _durationSeconds;

        /// <summary>A new fog state arrived at <paramref name="nowSeconds"/>; the fade towards it starts over.</summary>
        public void Restart(float nowSeconds)
        {
            if (_hasStarted)
            {
                _durationSeconds = nowSeconds - _startSeconds;
            }

            _startSeconds = nowSeconds;
            _hasStarted = true;
        }

        /// <summary>0 shows the previous state, 1 the newest; the first state shows at once.</summary>
        public float FractionAt(float nowSeconds)
        {
            if (!(_durationSeconds > 0f))
            {
                return 1f;
            }

            return Math.Min(1f, Math.Max(0f, (nowSeconds - _startSeconds) / _durationSeconds));
        }
    }
}

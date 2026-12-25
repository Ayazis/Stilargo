using System;

namespace Stilargo.Core.Water
{
    /// <summary>Tells when water has calmed down, so it needs no simulating until something disturbs it again.</summary>
    public sealed class WaveRest
    {
        // A wave this much smaller than it began no longer shows.
        private const float ShareLeft = 0.004f;

        private readonly float _calmSeconds;
        private float _secondsLeft;

        public WaveRest(WaterWavesSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            float wavesDieSeconds = -MathF.Log(ShareLeft) / settings.DampingPerSecond;
            _calmSeconds = MathF.Max(wavesDieSeconds, settings.DuckweedClosesSeconds);
        }

        public bool IsCalm => _secondsLeft <= 0f;

        public void Disturb()
        {
            _secondsLeft = _calmSeconds;
        }

        public void Tick(float seconds)
        {
            _secondsLeft = MathF.Max(0f, _secondsLeft - seconds);
        }
    }
}

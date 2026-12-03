using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Sound
{
    /// <summary>The sounds a side has heard recently; nearby repeats refresh one pulse instead of stacking.</summary>
    public sealed class NoiseMap
    {
        private readonly NoiseSettings _settings;
        private readonly List<NoisePulse> _pulses = new List<NoisePulse>();

        public NoiseMap(NoiseSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public IReadOnlyList<NoisePulse> Pulses => _pulses;

        public void Report(HeardNoise noise)
        {
            NoisePulse nearby = FindPulseWithinMergeRadius(noise);
            if (nearby != null)
            {
                nearby.Refresh(noise);
                return;
            }

            _pulses.Add(new NoisePulse(noise, _settings.PulseSeconds));
        }

        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must not be negative.");
            }

            foreach (NoisePulse pulse in _pulses)
            {
                pulse.Age(deltaSeconds);
            }

            _pulses.RemoveAll(pulse => pulse.IsExpired);
        }

        private NoisePulse FindPulseWithinMergeRadius(HeardNoise noise)
        {
            foreach (NoisePulse pulse in _pulses)
            {
                if (GroundDistance.Between(pulse.Position, noise.Position) <= _settings.MergeRadiusMetres)
                {
                    return pulse;
                }
            }

            return null;
        }
    }
}

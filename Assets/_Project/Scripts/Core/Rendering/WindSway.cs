using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// The lean of one swaying plant at a moment: a steady rocking plus a slower gust, each plant offset by its own
    /// phase so a row of trees never moves in step.
    /// </summary>
    public sealed class WindSway
    {
        private const float FullTurn = (float)(Math.PI * 2.0);
        private const float GustPhaseScale = 1.7f;

        private readonly WindSettings _settings;

        public WindSway(WindSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Lean in degrees at <paramref name="timeSeconds"/> for a plant with <paramref name="phase"/> (0–1).</summary>
        public float LeanDegrees(float timeSeconds, float phase)
        {
            if (!_settings.IsEnabled)
            {
                return 0f;
            }

            float steady = (float)Math.Sin(FullTurn * ((timeSeconds / _settings.PeriodSeconds) + phase));
            float gust = 0.5f + (0.5f * (float)Math.Sin(FullTurn * ((timeSeconds / _settings.GustPeriodSeconds) + (phase * GustPhaseScale))));
            float share = _settings.GustShare;
            return _settings.SwayDegrees * (((1f - share) * steady) + (share * gust * steady));
        }
    }
}

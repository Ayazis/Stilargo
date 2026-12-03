using System;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// Decides when a new mutant group appears: many groups early, thinning to a few as the match goes on,
    /// with at most one new group per spawn interval.
    /// </summary>
    public sealed class MutantPopulation
    {
        private readonly MutantSettings _settings;
        private float _elapsedSeconds;
        private float _spawnCooldownSeconds;

        public MutantPopulation(MutantSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public float ElapsedSeconds => _elapsedSeconds;

        public int DesiredGroupCount => DesiredGroupCountAt(_elapsedSeconds);

        public int DesiredGroupCountAt(float elapsedSeconds)
        {
            float progress = Math.Min(1f, Math.Max(0f, elapsedSeconds / _settings.ThinOutSeconds));
            float count = _settings.StartGroupCount + (_settings.EndGroupCount - _settings.StartGroupCount) * progress;
            return (int)Math.Round(count, MidpointRounding.AwayFromZero);
        }

        /// <summary>Advances the match clock; returns how many groups to spawn now (0 or 1).</summary>
        public int Tick(float deltaSeconds, int aliveGroupCount)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            if (aliveGroupCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(aliveGroupCount), aliveGroupCount, "Alive group count must not be negative.");
            }

            _elapsedSeconds += deltaSeconds;
            _spawnCooldownSeconds = Math.Max(0f, _spawnCooldownSeconds - deltaSeconds);
            if (aliveGroupCount >= DesiredGroupCount || _spawnCooldownSeconds > 0f)
            {
                return 0;
            }

            _spawnCooldownSeconds = _settings.SpawnIntervalSeconds;
            return 1;
        }
    }
}

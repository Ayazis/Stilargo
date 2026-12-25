using System;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// The companion gets worse stage by stage once found, until medicine stops it. Before that the clock stands still,
    /// so sneaking through the dark house costs nothing.
    /// </summary>
    public sealed class CompanionCondition
    {
        private readonly float _secondsPerStage;
        private float _secondsLeftInStage;
        private bool _hasStartedWorsening;

        public CompanionCondition(float secondsPerStage)
        {
            if (!(secondsPerStage > 0f) || float.IsInfinity(secondsPerStage))
            {
                throw new ArgumentOutOfRangeException(nameof(secondsPerStage), secondsPerStage, "Must be positive and finite.");
            }

            _secondsPerStage = secondsPerStage;
            _secondsLeftInStage = secondsPerStage;
        }

        public CompanionStage Stage { get; private set; } = CompanionStage.Weak;

        public bool IsDead => Stage == CompanionStage.Dead;

        public bool IsTreated => Stage == CompanionStage.Treated;

        /// <summary>True while time is running out for the companion.</summary>
        public bool IsWorsening => _hasStartedWorsening && !IsDead && !IsTreated;

        /// <summary>Time until the companion dies without medicine; 0 once dead or treated.</summary>
        public float SecondsToLive => IsDead || IsTreated ? 0f : _secondsLeftInStage + ((CompanionStage.Critical - Stage) * _secondsPerStage);

        /// <summary>From now on the companion gets worse.</summary>
        public void StartWorsening()
        {
            _hasStartedWorsening = true;
        }

        public void Treat()
        {
            if (IsDead)
            {
                throw new InvalidOperationException("Medicine doesn't help the dead.");
            }

            Stage = CompanionStage.Treated;
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            if (!IsWorsening)
            {
                return;
            }

            _secondsLeftInStage -= deltaSeconds;
            while (_secondsLeftInStage <= 0f && !IsDead)
            {
                Stage++;
                _secondsLeftInStage += _secondsPerStage;
            }
        }
    }
}

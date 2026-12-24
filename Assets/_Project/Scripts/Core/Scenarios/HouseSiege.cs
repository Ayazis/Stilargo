using System;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// The clock of the attack on the safe house: sends the waves and says when it is over, which is once every wave
    /// came and no attacker is left, or once the house has held long enough.
    /// </summary>
    public sealed class HouseSiege
    {
        private readonly SiegeSettings _settings;
        private float _elapsedSeconds;

        public HouseSiege(SiegeSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>A wave of this many mutants sets out for the house.</summary>
        public event Action<int> WaveSent;

        /// <summary>Raised once, when the attack is over; attackers still standing give up.</summary>
        public event Action Ended;

        public bool IsRunning { get; private set; }

        public bool IsOver { get; private set; }

        public int WavesSent { get; private set; }

        public float SecondsLeft => IsRunning ? Math.Max(0f, _settings.HoldSeconds - _elapsedSeconds) : 0f;

        public void Begin()
        {
            if (IsRunning || IsOver)
            {
                return;
            }

            IsRunning = true;
            SendDueWaves();
        }

        /// <param name="deltaSeconds">Time since the last call.</param>
        /// <param name="attackersAlive">How many of the mutants sent are still standing.</param>
        public void Tick(float deltaSeconds, int attackersAlive)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            if (!IsRunning)
            {
                return;
            }

            bool isBeaten = WavesSent == _settings.WaveCount && attackersAlive == 0;
            _elapsedSeconds += deltaSeconds;
            if (isBeaten || _elapsedSeconds >= _settings.HoldSeconds)
            {
                IsRunning = false;
                IsOver = true;
                Ended?.Invoke();
                return;
            }

            SendDueWaves();
        }

        private void SendDueWaves()
        {
            while (WavesSent < _settings.WaveCount && _elapsedSeconds >= WavesSent * _settings.SecondsBetweenWaves)
            {
                WavesSent++;
                WaveSent?.Invoke(_settings.MutantsPerWave);
            }
        }
    }
}

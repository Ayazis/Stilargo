using System;
using Stilargo.Core.Hill;
using Stilargo.Core.Rival;

namespace Stilargo.Core.Match
{
    /// <summary>
    /// Writes a running account of an AI-versus-AI match: a status line for both sides at a steady pace, every
    /// change of plan, a side being wiped out and the result. Each line goes to the writer it was given.
    /// </summary>
    public sealed class MatchChronicle
    {
        private const string Prefix = "[Match]";
        private const string StatusFormat = "{0} t={1:0}s hill={2} held Blue={3:0}s Red={4:0}s of {5:0}s | {6} | {7}";
        private const string PlanFormat = "{0} t={1:0}s {2} now: {3}";
        private const string WipedOutFormat = "{0} t={1:0}s {2} has no soldiers left";
        private const string OutcomeFormat = "{0} t={1:0}s result for {2}: {3}";

        private readonly HillControl _hill;
        private readonly SideStatus _player;
        private readonly SideStatus _rival;
        private Action<string> _write = _ => { };
        private float _intervalSeconds = AiVsAiSettings.DefaultLogIntervalSeconds;
        private float _elapsedSeconds;
        private float _secondsUntilStatus;
        private bool _wasPlayerWipedOut;
        private bool _wasRivalWipedOut;

        public MatchChronicle(HillControl hill, SideStatus player, SideStatus rival)
        {
            _hill = hill ?? throw new ArgumentNullException(nameof(hill));
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _rival = rival ?? throw new ArgumentNullException(nameof(rival));
            _player.Commander.StrategyChanged += strategy => WritePlan(_player, strategy);
            _rival.Commander.StrategyChanged += strategy => WritePlan(_rival, strategy);
        }

        public MatchChronicle WritingTo(Action<string> write)
        {
            _write = write ?? throw new ArgumentNullException(nameof(write));
            return this;
        }

        public MatchChronicle Every(float intervalSeconds)
        {
            if (!(intervalSeconds > 0f) || float.IsInfinity(intervalSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(intervalSeconds), intervalSeconds, "Must be positive and finite.");
            }

            _intervalSeconds = intervalSeconds;
            return this;
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            _elapsedSeconds += deltaSeconds;
            _wasPlayerWipedOut = NoteWipeOut(_player, _wasPlayerWipedOut);
            _wasRivalWipedOut = NoteWipeOut(_rival, _wasRivalWipedOut);
            _secondsUntilStatus -= deltaSeconds;
            if (_secondsUntilStatus > 0f)
            {
                return;
            }

            _secondsUntilStatus = _intervalSeconds;
            WriteStatus();
        }

        /// <summary>Writes the final status and the result, seen from the player's side.</summary>
        public void Conclude(MatchOutcome outcome)
        {
            WriteStatus();
            _write(string.Format(OutcomeFormat, Prefix, _elapsedSeconds, _player.Name, outcome));
        }

        private void WriteStatus()
        {
            _write(string.Format(
                StatusFormat, Prefix, _elapsedSeconds, _hill.State, _hill.HeldSeconds, _hill.RivalHeldSeconds, _hill.Settings.HoldDurationSeconds,
                _player.Describe(), _rival.Describe()));
        }

        private void WritePlan(SideStatus side, IRivalStrategy strategy)
        {
            _write(string.Format(PlanFormat, Prefix, _elapsedSeconds, side.Name, strategy.Name));
        }

        private bool NoteWipeOut(SideStatus side, bool wasWipedOut)
        {
            bool isWipedOut = side.Commander.IsDefeated;
            if (isWipedOut && !wasWipedOut)
            {
                _write(string.Format(WipedOutFormat, Prefix, _elapsedSeconds, side.Name));
            }

            return isWipedOut;
        }
    }
}

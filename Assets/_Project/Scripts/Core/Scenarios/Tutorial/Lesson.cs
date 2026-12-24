using System;

namespace Stilargo.Core.Scenarios.Tutorial
{
    /// <summary>One thing the tutorial explains: what it says, when that is of use and when it has been learned.</summary>
    public sealed class Lesson
    {
        private readonly PharmacyMilestone? _goal;
        private readonly Func<string> _text;
        private readonly Func<bool> _isLearned;
        private Func<bool> _isUseful = () => true;
        private float _secondsLeft = float.PositiveInfinity;

        /// <param name="goal">The goal it helps with; null for something that can come up at any time.</param>
        public Lesson(PharmacyMilestone? goal, Func<string> text, Func<bool> isLearned)
        {
            _goal = goal;
            _text = text ?? throw new ArgumentNullException(nameof(text));
            _isLearned = isLearned ?? throw new ArgumentNullException(nameof(isLearned));
        }

        public string Text => _text();

        public bool IsOver { get; private set; }

        /// <summary>Only shown while this holds.</summary>
        public Lesson While(Func<bool> isUseful)
        {
            _isUseful = isUseful ?? throw new ArgumentNullException(nameof(isUseful));
            return this;
        }

        /// <summary>For something the player may leave alone: it is over after being shown this long.</summary>
        public Lesson ForAtMost(float seconds)
        {
            _secondsLeft = seconds > 0f ? seconds : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be positive.");
            return this;
        }

        public bool Suits(PharmacyMilestone goal)
        {
            return !IsOver && (!_goal.HasValue || _goal.Value == goal) && _isUseful();
        }

        /// <summary>Something learned once is never explained again, also when it was done before its turn came.</summary>
        public void Review()
        {
            IsOver |= _isLearned();
        }

        public void Show(float seconds)
        {
            _secondsLeft -= seconds;
            IsOver |= _secondsLeft <= 0f;
        }
    }
}

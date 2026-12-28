using System;

namespace Stilargo.Core.Difficulties
{
    /// <summary>
    /// The difficulty of this match and the one picked for the next: a match is set up with its difficulty, so a new pick
    /// counts after a restart. Only god mode counts at once, see <see cref="DifficultyAdjustment.ApplyProtection"/>.
    /// </summary>
    public sealed class DifficultyChoice
    {
        private readonly DifficultyLevels _levels;
        private readonly IDifficultyStore _store;

        public DifficultyChoice(DifficultyLevels levels, IDifficultyStore store)
        {
            _levels = levels ?? throw new ArgumentNullException(nameof(levels));
            _store = store ?? throw new ArgumentNullException(nameof(store));

            // A saved difficulty may since have been renamed or taken out of the file.
            DifficultyLevel saved = _store.TryLoad(out string name) ? _levels.Find(name) : null;
            Current = saved ?? _levels.Default;
            Picked = Current;
        }

        public event Action PickChanged;

        /// <summary>What this match is played on.</summary>
        public DifficultyLevel Current { get; }

        /// <summary>What the next match is played on.</summary>
        public DifficultyLevel Picked { get; private set; }

        public bool NeedsRestart => Picked != Current;

        public void PickNext()
        {
            Picked = _levels.After(Picked);
            _store.Save(Picked.Name);
            PickChanged?.Invoke();
        }
    }
}

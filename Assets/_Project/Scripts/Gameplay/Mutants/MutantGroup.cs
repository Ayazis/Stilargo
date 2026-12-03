using System;
using Stilargo.Gameplay.Combat;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Counts a group's living mutants and reports when the last one has died.</summary>
    public sealed class MutantGroup
    {
        private int _aliveCount;

        public event Action Wiped;

        public void Add(CombatUnit mutant)
        {
            if (mutant == null)
            {
                throw new ArgumentNullException(nameof(mutant));
            }

            _aliveCount++;
            mutant.Died += OnMemberDied;
        }

        private void OnMemberDied()
        {
            _aliveCount--;
            if (_aliveCount > 0)
            {
                return;
            }

            Wiped?.Invoke();
        }
    }
}

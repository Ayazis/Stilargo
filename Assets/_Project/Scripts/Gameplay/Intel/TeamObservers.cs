using System;
using System.Collections;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Intel;
using Stilargo.Gameplay.Combat;

namespace Stilargo.Gameplay.Intel
{
    /// <summary>A team's living soldiers as ownership observers, read from the team's live unit list.</summary>
    public sealed class TeamObservers : IEnumerable<IIntelObserver>
    {
        private readonly IReadOnlyList<ICombatTarget> _units;
        private readonly Dictionary<CombatUnit, CombatUnitObserver> _observerByUnit = new Dictionary<CombatUnit, CombatUnitObserver>();

        public TeamObservers(IReadOnlyList<ICombatTarget> units)
        {
            _units = units ?? throw new ArgumentNullException(nameof(units));
        }

        public IEnumerator<IIntelObserver> GetEnumerator()
        {
            foreach (ICombatTarget target in _units)
            {
                CombatUnit unit = target as CombatUnit;
                if (unit == null)
                {
                    continue;
                }

                if (!_observerByUnit.TryGetValue(unit, out CombatUnitObserver observer))
                {
                    observer = new CombatUnitObserver(unit);
                    _observerByUnit.Add(unit, observer);
                }

                yield return observer;
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}

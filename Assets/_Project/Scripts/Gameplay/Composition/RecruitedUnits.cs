using System;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Announces soldiers recruited during the match. <see cref="CombatInstaller"/> builds each recruit's combat and
    /// then raises the event; every other installer that sets up scene units does the same for the recruit there.
    /// </summary>
    public sealed class RecruitedUnits
    {
        public event Action<SelectableUnit> PlayerUnitJoined;

        public event Action<CombatUnit> EnemyUnitJoined;

        internal void AnnouncePlayerUnit(SelectableUnit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            PlayerUnitJoined?.Invoke(unit);
        }

        internal void AnnounceEnemyUnit(CombatUnit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            EnemyUnitJoined?.Invoke(unit);
        }
    }
}

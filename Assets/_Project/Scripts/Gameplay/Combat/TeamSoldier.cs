using System;
using Stilargo.Core.Fortification;
using Stilargo.Core.Healing;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>A soldier of one team that can recover health, e.g. while resting in one of its team's houses.</summary>
    public sealed class TeamSoldier : IHealable
    {
        private readonly Team _team;
        private readonly CombatUnit _unit;

        public TeamSoldier(Team team, CombatUnit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            _team = team;
            _unit = unit;
        }

        public bool IsOnTeam(Team team)
        {
            return team == _team;
        }

        // A destroyed unit compares equal to null in Unity; it has nothing left to heal.
        public void HealFraction(float fractionOfMax)
        {
            if (_unit == null)
            {
                return;
            }

            _unit.HealFraction(fractionOfMax);
        }
    }
}

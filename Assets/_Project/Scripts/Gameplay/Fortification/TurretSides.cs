using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;

namespace Stilargo.Gameplay.Fortification
{
    /// <summary>What each team's turrets shoot at: live lists of the other team's soldiers.</summary>
    public sealed class TurretSides
    {
        private readonly IReadOnlyList<ICombatTarget> _rivalUnits;
        private readonly IReadOnlyList<ICombatTarget> _playerUnits;

        public TurretSides(IReadOnlyList<ICombatTarget> rivalUnits, IReadOnlyList<ICombatTarget> playerUnits)
        {
            _rivalUnits = rivalUnits ?? throw new ArgumentNullException(nameof(rivalUnits));
            _playerUnits = playerUnits ?? throw new ArgumentNullException(nameof(playerUnits));
        }

        public IReadOnlyList<ICombatTarget> TargetsOf(Team crew)
        {
            return crew == Team.Blue ? _rivalUnits : _playerUnits;
        }
    }
}

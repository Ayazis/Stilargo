using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Intel;
using Stilargo.Gameplay.Combat;

namespace Stilargo.Gameplay.Intel
{
    /// <summary>The units in a team's target list (enemy soldiers and mutants), leaving out houses and other targets.</summary>
    public sealed class EnemyUnitSources : ISightingSources
    {
        private readonly IReadOnlyList<ICombatTarget> _targets;

        public EnemyUnitSources(IReadOnlyList<ICombatTarget> targets)
        {
            _targets = targets ?? throw new ArgumentNullException(nameof(targets));
        }

        public IEnumerable<ICombatTarget> Current => _targets.OfType<CombatUnit>();
    }
}

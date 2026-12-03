using System;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Adapts a body factory method (such as the combat installer's) to <see cref="IMutantBodySource"/>.</summary>
    public sealed class MutantBodySource : IMutantBodySource
    {
        private readonly Func<Vector3, CombatUnit> _create;

        public MutantBodySource(Func<Vector3, CombatUnit> create)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
        }

        public CombatUnit Create(Vector3 position)
        {
            return _create(position);
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Read-only view over two live target lists, e.g. both teams' soldiers, without copying them.</summary>
    public sealed class CombinedTargets : IReadOnlyList<ICombatTarget>
    {
        private readonly IReadOnlyList<ICombatTarget> _first;
        private readonly IReadOnlyList<ICombatTarget> _second;

        public CombinedTargets(IReadOnlyList<ICombatTarget> first, IReadOnlyList<ICombatTarget> second)
        {
            _first = first ?? throw new ArgumentNullException(nameof(first));
            _second = second ?? throw new ArgumentNullException(nameof(second));
        }

        public int Count => _first.Count + _second.Count;

        public ICombatTarget this[int index]
        {
            get
            {
                if (index < 0 || index >= Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index), index, "Index is outside the combined lists.");
                }

                return index < _first.Count ? _first[index] : _second[index - _first.Count];
            }
        }

        public IEnumerator<ICombatTarget> GetEnumerator()
        {
            for (int index = 0; index < _first.Count; index++)
            {
                yield return _first[index];
            }

            for (int index = 0; index < _second.Count; index++)
            {
                yield return _second[index];
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}

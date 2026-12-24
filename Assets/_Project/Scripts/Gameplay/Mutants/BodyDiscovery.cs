using System;
using System.Collections.Generic;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Turns every mutant that is stabbed from behind or knocked out into a body, and lets the mutants on their feet
    /// look for bodies. The rules live in <see cref="MutantBodies"/> and <see cref="BodyFinder"/>.
    /// </summary>
    public sealed class BodyDiscovery : MonoBehaviour
    {
        private readonly List<(CombatUnit Unit, BodyFinder Finder)> _finders = new List<(CombatUnit, BodyFinder)>();
        private MutantBodies _bodies;
        private BodySettings _settings;

        public void Construct(MutantBodies bodies, BodySettings settings)
        {
            _bodies = bodies ?? throw new ArgumentNullException(nameof(bodies));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Watch(CombatUnit mutant)
        {
            MutantWanderer wanderer = mutant.GetComponent<MutantWanderer>();
            _finders.RemoveAll(finder => finder.Unit == null);
            _finders.Add((mutant, new BodyFinder(wanderer.Mind, _bodies, _settings)));
            mutant.Downed += () =>
            {
                if (wanderer.IsTakenDown || mutant.Vitals.IsUnconscious)
                {
                    _bodies.Add(new FallenMutant(mutant));
                }
            };
        }

        private void Update()
        {
            _bodies.Tick(Time.deltaTime);
            if (_bodies.All.Count == 0)
            {
                return;
            }

            foreach ((CombatUnit unit, BodyFinder finder) in _finders)
            {
                if (unit != null && unit.IsAlive)
                {
                    finder.Look(unit.Position);
                }
            }
        }
    }
}

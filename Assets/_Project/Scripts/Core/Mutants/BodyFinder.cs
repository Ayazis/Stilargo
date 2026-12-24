using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// One mutant's eye for bodies. The first time it sees one lying in the open it goes to look, and it shakes an
    /// unconscious one awake when it gets there. A mutant after its prey pays bodies no attention.
    /// </summary>
    public sealed class BodyFinder
    {
        private readonly MutantMind _mind;
        private readonly MutantBodies _bodies;
        private readonly BodySettings _settings;
        private readonly HashSet<MutantBody> _found = new HashSet<MutantBody>();

        public BodyFinder(MutantMind mind, MutantBodies bodies, BodySettings settings)
        {
            _mind = mind ?? throw new ArgumentNullException(nameof(mind));
            _bodies = bodies ?? throw new ArgumentNullException(nameof(bodies));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Look(Vector3 position)
        {
            if (_mind.IsChasing)
            {
                return;
            }

            foreach (MutantBody body in _bodies.All)
            {
                if (!body.IsInTheOpen || !_mind.Senses.Sees(position, body.Position, _settings.SightMetres))
                {
                    continue;
                }

                if (_found.Add(body))
                {
                    _mind.Notice(body.Position);
                }

                if (body.IsUnconscious && GroundDistance.Between(position, body.Position) <= _settings.WakeReachMetres)
                {
                    body.Wake();
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>Every silently felled mutant that can still be found or carried.</summary>
    public sealed class MutantBodies
    {
        private readonly List<MutantBody> _all = new List<MutantBody>();
        private readonly BodySettings _settings;
        private readonly ISightLine _sightLine;

        public MutantBodies(BodySettings settings, ISightLine sightLine)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _sightLine = sightLine ?? throw new ArgumentNullException(nameof(sightLine));
        }

        public IReadOnlyList<MutantBody> All => _all;

        public MutantBody Add(IFallenMutant mutant)
        {
            var body = new MutantBody(mutant, _settings.LieSeconds);
            _all.Add(body);
            return body;
        }

        public void Tick(float deltaSeconds)
        {
            _all.RemoveAll(body => body.IsGone);
            foreach (MutantBody body in _all)
            {
                body.Tick(deltaSeconds);
            }
        }

        /// <summary>The nearest body in the open within reach, not one behind a wall or a shut door; null for none.</summary>
        public MutantBody NearestTo(Vector3 position, float reachMetres)
        {
            MutantBody nearest = null;
            float best = reachMetres;
            foreach (MutantBody body in _all)
            {
                if (!body.IsInTheOpen)
                {
                    continue;
                }

                float distance = GroundDistance.Between(position, body.Position);
                if (distance <= best && _sightLine.IsClear(position, body.Position))
                {
                    nearest = body;
                    best = distance;
                }
            }

            return nearest;
        }
    }
}

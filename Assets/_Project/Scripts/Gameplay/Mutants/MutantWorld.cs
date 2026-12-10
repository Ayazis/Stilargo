using System;
using Stilargo.Core.Mutants;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>The scene services a mutant director needs: bodies, spawn spots, both teams' target lists and what blocks a mutant's view.</summary>
    public sealed class MutantWorld
    {
        public MutantWorld(IMutantBodySource bodies, IMutantSpawnArea area, IMutantTargetRegistry registry)
        {
            Bodies = bodies ?? throw new ArgumentNullException(nameof(bodies));
            Area = area ?? throw new ArgumentNullException(nameof(area));
            Registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public IMutantBodySource Bodies { get; }
        public IMutantSpawnArea Area { get; }
        public IMutantTargetRegistry Registry { get; }

        /// <summary>What blocks a mutant's view; null until <see cref="WithSight"/> is called.</summary>
        public ISightLine SightLine { get; private set; }

        /// <summary>Which soldiers are inside buildings; null until <see cref="WithSight"/> is called.</summary>
        public IShelteredTargets Shelters { get; private set; }

        public bool HasSight => SightLine != null && Shelters != null;

        public MutantWorld WithSight(ISightLine sightLine, IShelteredTargets shelters)
        {
            SightLine = sightLine ?? throw new ArgumentNullException(nameof(sightLine));
            Shelters = shelters ?? throw new ArgumentNullException(nameof(shelters));
            return this;
        }
    }
}

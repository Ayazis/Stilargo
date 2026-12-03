using System;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>The scene services a mutant director needs: bodies, spawn spots and both teams' target lists.</summary>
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
    }
}

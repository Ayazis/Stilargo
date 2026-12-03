using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using Stilargo.Core.Mutants;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>The rules every spawned mutant is built from, and the humans it hunts.</summary>
    public sealed class MutantSpawnSetup
    {
        public MutantSpawnSetup(MutantSettings settings, InjurySettings injuries, IReadOnlyList<ICombatTarget> humans)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Injuries = injuries ?? throw new ArgumentNullException(nameof(injuries));
            Humans = humans ?? throw new ArgumentNullException(nameof(humans));
        }

        public MutantSettings Settings { get; }
        public InjurySettings Injuries { get; }
        public IReadOnlyList<ICombatTarget> Humans { get; }
    }
}

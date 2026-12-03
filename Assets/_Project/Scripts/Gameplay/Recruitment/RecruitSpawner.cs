using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Recruitment
{
    /// <summary>Spawns one side's recruits at that side's home, which can move during the match (e.g. to a new base).</summary>
    public sealed class RecruitSpawner : IRecruitSpawner
    {
        private readonly IReadOnlyList<ICombatTarget> _livingUnits;
        private readonly Func<System.Numerics.Vector3> _home;
        private readonly Func<Vector3, Soldier> _spawn;

        /// <param name="livingUnits">Live list of the side's living soldiers.</param>
        /// <param name="home">Where a recruit appears, on the ground; read at each spawn.</param>
        /// <param name="spawn">Puts a soldier of this side at a point on the NavMesh and returns them.</param>
        public RecruitSpawner(IReadOnlyList<ICombatTarget> livingUnits, Func<System.Numerics.Vector3> home, Func<Vector3, Soldier> spawn)
        {
            _livingUnits = livingUnits ?? throw new ArgumentNullException(nameof(livingUnits));
            _home = home ?? throw new ArgumentNullException(nameof(home));
            _spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
        }

        public int LivingUnits => _livingUnits.Count;

        public Soldier Spawn()
        {
            return _spawn(_home().ToUnity());
        }
    }
}

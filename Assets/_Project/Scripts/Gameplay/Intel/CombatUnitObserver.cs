using System;
using System.Numerics;
using Stilargo.Core.Intel;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Fog;

namespace Stilargo.Gameplay.Intel
{
    /// <summary>A soldier as an ownership observer: its position, Recon level and current sight radius.</summary>
    public sealed class CombatUnitObserver : IIntelObserver
    {
        private readonly CombatUnit _unit;
        private readonly VisionSourceComponent _vision;

        public CombatUnitObserver(CombatUnit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            _unit = unit;
            _vision = unit.GetComponent<VisionSourceComponent>();
        }

        public bool IsAlive => _unit != null && _unit.IsAlive;

        public Vector3 Position => _unit.Position;

        public int ReconLevel => _unit.Soldier == null ? 0 : _unit.Soldier.Skills.LevelOf(Skill.Recon);

        public float SightRadiusMetres => _vision == null ? 0f : _vision.VisionRadius;
    }
}

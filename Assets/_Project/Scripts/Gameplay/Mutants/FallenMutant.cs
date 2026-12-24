using System;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>A downed mutant unit as the body the rules move, hide and wake.</summary>
    public sealed class FallenMutant : IFallenMutant
    {
        private readonly CombatUnit _unit;

        public FallenMutant(CombatUnit unit)
        {
            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
        }

        public System.Numerics.Vector3 Position => _unit.Position;

        public bool IsDown => _unit != null && _unit.IsDown;

        public bool IsUnconscious => _unit != null && _unit.Vitals.IsUnconscious;

        public bool HoldsCondition
        {
            set => _unit.HoldsCondition = value;
        }

        public void MoveTo(System.Numerics.Vector3 position)
        {
            _unit.transform.position = position.ToUnity();
        }

        public void Wake()
        {
            _unit.Rescue();
        }

        // Switched off, not destroyed: whoever still lists the unit finds it lying down, as before.
        public void Vanish()
        {
            _unit.gameObject.SetActive(false);
        }
    }
}

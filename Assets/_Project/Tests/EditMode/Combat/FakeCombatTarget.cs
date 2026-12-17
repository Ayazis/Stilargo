using System;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class FakeCombatTarget : ICombatTarget, IStealthTarget
    {
        private readonly Health _health;

        public FakeCombatTarget(Vector3 position, float maxHealth)
        {
            Position = position;
            _health = new Health(maxHealth);
        }

        public event Action Died
        {
            add
            {
                _health.Died += value;
            }

            remove
            {
                _health.Died -= value;
            }
        }

        public Vector3 Position { get; set; }

        public float VisibilityMultiplier { get; set; } = 1f;

        public float NoiseRadiusMetres { get; set; }

        public float HealthFraction => _health.Fraction;

        public bool IsAlive => _health.IsAlive;

        public float CurrentHealth => _health.Current;

        public CombatProtection Protection { get; set; } = CombatProtection.None;

        public void TakeDamage(float amount)
        {
            _health.TakeDamage(amount);
        }
    }
}

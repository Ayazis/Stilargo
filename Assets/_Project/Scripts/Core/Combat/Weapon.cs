using System;
using System.Numerics;

namespace Stilargo.Core.Combat
{
    public sealed class Weapon
    {
        private readonly IRandomSource _random;
        private float _remainingCooldown;
        private float _rangeBonus;
        private float _hitChanceBonus;
        private float _hitChanceMultiplier = 1f;

        public Weapon(WeaponSettings settings)
            : this(settings, new SystemRandomSource())
        {
        }

        public Weapon(WeaponSettings settings, IRandomSource random)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public WeaponSettings Settings { get; internal set; }

        public bool IsReady => _remainingCooldown <= 0f;

        /// <summary>Base range plus the current position bonus, in metres.</summary>
        public float EffectiveRange => Settings.Range + _rangeBonus;

        /// <summary>Base hit chance plus the shooter's skill bonus (never above 1), times the shooter's impairments.</summary>
        public float EffectiveHitChance => Math.Min(1f, Settings.HitChance + _hitChanceBonus) * _hitChanceMultiplier;

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            _remainingCooldown = Math.Max(0f, _remainingCooldown - deltaSeconds);
        }

        public void SetRangeBonus(float metres)
        {
            _rangeBonus = BonusMetres.Require(metres, nameof(metres));
        }

        /// <summary>Replaces the skill bonus on hit chance; it changes as the shooter levels up.</summary>
        public void SetHitChanceBonus(float hitChance)
        {
            if (!(hitChance >= 0f && hitChance <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(hitChance), hitChance, "Hit chance bonus must be in [0, 1].");
            }

            _hitChanceBonus = hitChance;
        }

        /// <summary>Replaces what injuries and incoming fire do to the shooter's aim; 1 means no effect.</summary>
        public void SetHitChanceMultiplier(float multiplier)
        {
            if (!(multiplier >= 0f && multiplier <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(multiplier), multiplier, "Hit chance multiplier must be in [0, 1].");
            }

            _hitChanceMultiplier = multiplier;
        }

        public bool IsInRange(Vector3 from, Vector3 to)
        {
            return GroundDistance.Between(from, to) <= EffectiveRange;
        }

        /// <summary>A ready weapon with a living target in range always spends its cooldown, hit or miss.</summary>
        public FireOutcome TryFire(Vector3 shooterPosition, ICombatTarget target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (!IsReady || !target.IsAlive || !IsInRange(shooterPosition, target.Position))
            {
                return FireOutcome.NotFired;
            }

            _remainingCooldown = Settings.CooldownSeconds;
            return ResolveContact(target);
        }

        internal FireOutcome ResolveContact(ICombatTarget target)
        {
            CombatProtection protection = target.Protection;

            if (_random.NextFloat() >= EffectiveHitChance * protection.HitChanceMultiplier)
            {
                return FireOutcome.Missed;
            }

            target.TakeDamage(Settings.Damage * protection.DamageMultiplier);
            return FireOutcome.Hit;
        }
    }
}

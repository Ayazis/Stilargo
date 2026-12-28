using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Injuries
{
    /// <summary>
    /// A soldier's health and injury state. At 0 HP a soldier goes down instead of dying, then bleeds out unless
    /// rescued. Falling below the injured threshold wounds an arm or a leg, which lowers hit chance or move speed.
    /// A bandage treats that wound. Light injuries heal over time. <see cref="IsAlive"/> means "can still fight": downed soldiers are out of it.
    /// </summary>
    public sealed class SoldierVitals : IDamageable, IImpairment
    {
        private const float NoEffect = 1f;
        private const float CoinFlip = 0.5f;

        private readonly InjurySettings _settings;
        private readonly IRandomSource _random;
        private Func<bool> _isInvulnerable = () => false;
        private float _unconsciousSeconds;

        public SoldierVitals(float maxHealth, InjurySettings settings, IRandomSource random)
        {
            if (!(maxHealth > 0f) || float.IsInfinity(maxHealth))
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth), maxHealth, "Max health must be positive and finite.");
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Max = maxHealth;
            Current = maxHealth;
        }

        /// <summary>Raised when the soldier bled out; this is final.</summary>
        public event Action Died;

        public event Action Downed;

        public event Action Rescued;

        /// <summary>Raised whenever <see cref="State"/> or <see cref="Site"/> changes.</summary>
        public event Action Changed;

        public float Max { get; }

        public float Current { get; private set; }

        public float Fraction => Current / Max;

        public InjuryState State { get; private set; } = InjuryState.Healthy;

        public InjurySite Site { get; private set; } = InjurySite.None;

        /// <summary>Seconds of bleeding left at the normal rate; only meaningful while down.</summary>
        public float BleedOutRemainingSeconds { get; private set; }

        public bool IsAlive => State < InjuryState.Down;

        public bool IsDown => State == InjuryState.Down;

        /// <summary>True while an arm or leg is wounded; only treatment takes that away.</summary>
        public bool IsWounded => Site != InjurySite.None;

        /// <summary>True when a bandage would do something.</summary>
        public bool NeedsTreatment => IsAlive && (IsWounded || Current < Max);

        public bool IsUnconscious => _unconsciousSeconds > 0f;

        /// <summary>True when no damage counts; a wound the soldier started with still needs treatment.</summary>
        public bool IsInvulnerable => _isInvulnerable();

        /// <summary>Asked at every hit, so the protection can come and go during a match.</summary>
        public void ProtectWhile(Func<bool> isInvulnerable)
        {
            _isInvulnerable = isInvulnerable ?? throw new ArgumentNullException(nameof(isInvulnerable));
        }

        /// <summary>Incapacitation uses the same pose and navigation shutdown as a fall, without injury or bleeding.</summary>
        public void KnockOut(float durationSeconds)
        {
            if (!(durationSeconds > 0f) || float.IsInfinity(durationSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            }

            if (!IsAlive)
            {
                throw new InvalidOperationException("Only an active unit can be knocked out.");
            }

            _unconsciousSeconds = durationSeconds;
            SetState(InjuryState.Down);
            Downed?.Invoke();
        }

        /// <summary>Starts a fresh soldier hurt: with this share of health left and a wound at <paramref name="site"/>.</summary>
        public void StartHurt(float healthFraction, InjurySite site)
        {
            if (!(healthFraction > 0f && healthFraction < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(healthFraction), healthFraction, "Must be between 0 and 1.");
            }

            if (State != InjuryState.Healthy)
            {
                throw new InvalidOperationException($"Only a healthy soldier can start hurt, not one that is {State}.");
            }

            Site = site;
            Current = Max * healthFraction;
            UpdateStateFromHealth();
        }

        /// <summary>First aid with a bandage: heals and treats the wounded arm or leg.</summary>
        public void Treat(float healing)
        {
            HealInShelter(healing);
            if (IsAlive && IsWounded)
            {
                Site = InjurySite.None;
                Changed?.Invoke();
            }
        }

        public float HitChanceMultiplier => Site == InjurySite.Arm ? _settings.ArmInjuryHitChanceMultiplier : NoEffect;

        public float MoveSpeedMultiplier => Site == InjurySite.Leg ? _settings.LegInjuryMoveSpeedMultiplier : NoEffect;

        public void TakeDamage(float amount)
        {
            if (float.IsNaN(amount) || amount < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Damage must be a non-negative number.");
            }

            if (!IsAlive || IsInvulnerable)
            {
                return;
            }

            Current = Math.Max(0f, Current - amount);
            if (Current <= 0f)
            {
                GoDown();
                return;
            }

            if (Fraction < _settings.InjuredBelowHealthFraction)
            {
                WoundIfUnhurt();
            }

            UpdateStateFromHealth();
        }

        /// <param name="bleedMultiplier">1 while nobody helps; lower under first aid.</param>
        public void Tick(float deltaSeconds, float bleedMultiplier)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            if (!(bleedMultiplier >= 0f && bleedMultiplier <= NoEffect))
            {
                throw new ArgumentOutOfRangeException(nameof(bleedMultiplier), bleedMultiplier, "Bleed multiplier must be in [0, 1].");
            }

            if (IsUnconscious)
            {
                if (deltaSeconds >= _unconsciousSeconds)
                {
                    Rescue();
                }
                else
                {
                    _unconsciousSeconds -= deltaSeconds;
                }

                return;
            }

            if (IsDown)
            {
                Bleed(deltaSeconds * bleedMultiplier);
                return;
            }

            if (State == InjuryState.Healthy || State == InjuryState.LightlyInjured)
            {
                Heal(deltaSeconds * _settings.LightInjuryHealingHealthPerSecond);
            }
        }

        /// <summary>
        /// Heals a soldier resting in shelter, e.g. in one of its team's houses, whatever its injury; the wounded arm
        /// or leg stays wounded. A downed soldier must be rescued first, and the dead stay dead.
        /// </summary>
        public void HealInShelter(float amount)
        {
            if (float.IsNaN(amount) || amount < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Healing must be a non-negative number.");
            }

            if (!IsAlive)
            {
                return;
            }

            Heal(amount);
        }

        /// <summary>Brings a downed soldier back, injured, after it reached safety.</summary>
        public void Rescue()
        {
            if (!IsDown)
            {
                throw new InvalidOperationException($"Only a downed soldier can be rescued, not one that is {State}.");
            }

            if (IsUnconscious)
            {
                _unconsciousSeconds = 0f;
            }
            else
            {
                Current = Max * _settings.RescuedHealthFraction;
            }

            UpdateStateFromHealth();
            Rescued?.Invoke();
        }

        private void GoDown()
        {
            WoundIfUnhurt();
            BleedOutRemainingSeconds = _settings.BleedOutSeconds;
            SetState(InjuryState.Down);
            Downed?.Invoke();
        }

        private void Bleed(float seconds)
        {
            if (IsInvulnerable)
            {
                return;
            }

            BleedOutRemainingSeconds = Math.Max(0f, BleedOutRemainingSeconds - seconds);
            if (BleedOutRemainingSeconds > 0f)
            {
                return;
            }

            SetState(InjuryState.Dead);
            Died?.Invoke();
        }

        private void Heal(float amount)
        {
            if (Current >= Max)
            {
                return;
            }

            Current = Math.Min(Max, Current + amount);
            UpdateStateFromHealth();
        }

        private void UpdateStateFromHealth()
        {
            float fraction = Fraction;
            if (fraction < _settings.InjuredBelowHealthFraction)
            {
                SetState(InjuryState.Injured);
                return;
            }

            SetState(fraction < _settings.LightlyInjuredBelowHealthFraction ? InjuryState.LightlyInjured : InjuryState.Healthy);
        }

        private void WoundIfUnhurt()
        {
            if (Site != InjurySite.None)
            {
                return;
            }

            Site = _random.NextFloat() < CoinFlip ? InjurySite.Arm : InjurySite.Leg;
            Changed?.Invoke();
        }

        private void SetState(InjuryState state)
        {
            if (state == State)
            {
                return;
            }

            State = state;
            Changed?.Invoke();
        }
    }
}

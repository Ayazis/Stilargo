using System;

namespace Stilargo.Core.Combat
{
    /// <summary>Movement and sound values for the three postures, loaded with Combat.json.</summary>
    public sealed class StealthSettings
    {
        public const float DefaultWalkNoise = 5f;
        public const float DefaultJogNoise = 12f;
        public const float DefaultCrouchNoise = 0f;
        public const float DefaultCrouchSpeed = 0.75f;
        public const float DefaultCrouchVisibility = 0.6f;
        public const float DefaultProneNoise = 0.6f;
        public const float DefaultProneSpeed = 0.3f;
        public const float DefaultProneVisibility = 0.35f;
        public const float DefaultKnockOutReach = 2.5f;
        public const float DefaultThrowRange = 10f;
        public const float DefaultTakedownStandOff = 1f;
        public const float DefaultTakedownGiveUpSeconds = 3f;
        // The agents stop a little short of the exact spot behind the victim.
        private const float TakedownArrivalSlack = 0.35f;
        public const float DefaultLureNoise = 14f;
        public const float DefaultLureCooldown = 8f;

        public float WalkNoise { get; private set; } = DefaultWalkNoise;
        public float JogNoise { get; private set; } = DefaultJogNoise;
        public float CrouchNoise { get; private set; } = DefaultCrouchNoise;
        public float CrouchSpeed { get; private set; } = DefaultCrouchSpeed;
        public float CrouchVisibility { get; private set; } = DefaultCrouchVisibility;
        public float ProneNoise { get; private set; } = DefaultProneNoise;
        public float ProneSpeed { get; private set; } = DefaultProneSpeed;
        public float ProneVisibility { get; private set; } = DefaultProneVisibility;
        public float KnockOutReach { get; private set; } = DefaultKnockOutReach;
        public float ThrowRange { get; private set; } = DefaultThrowRange;
        public float TakedownStandOff { get; private set; } = DefaultTakedownStandOff;
        public float TakedownGiveUpSeconds { get; private set; } = DefaultTakedownGiveUpSeconds;

        /// <summary>Farther off than this the blade would visibly fall short, so the soldier closes in first.</summary>
        public float TakedownStrikeMetres => TakedownStandOff + TakedownArrivalSlack;
        public float LureNoise { get; private set; } = DefaultLureNoise;
        public float LureCooldown { get; private set; } = DefaultLureCooldown;

        public StealthSettings WithFootsteps(float walk, float jog)
        {
            WalkNoise = Positive(walk, nameof(walk));
            JogNoise = Positive(jog, nameof(jog));
            return this;
        }

        public StealthSettings WithCrouch(float speed, float visibility, float noise)
        {
            if (!(noise >= 0f) || float.IsInfinity(noise))
            {
                throw new ArgumentOutOfRangeException(nameof(noise), noise, "Must be non-negative and finite.");
            }

            CrouchSpeed = Fraction(speed, nameof(speed));
            CrouchVisibility = Fraction(visibility, nameof(visibility));
            CrouchNoise = noise;
            return this;
        }

        public StealthSettings WithProne(float speed, float visibility, float noise)
        {
            ProneSpeed = Fraction(speed, nameof(speed));
            ProneVisibility = Fraction(visibility, nameof(visibility));
            ProneNoise = Positive(noise, nameof(noise));
            return this;
        }

        public StealthSettings WithKnockOutReach(float reach)
        {
            KnockOutReach = Positive(reach, nameof(reach));
            return this;
        }

        public StealthSettings WithTakedown(float standOffMetres, float giveUpSeconds)
        {
            TakedownStandOff = Positive(standOffMetres, nameof(standOffMetres));
            TakedownGiveUpSeconds = Positive(giveUpSeconds, nameof(giveUpSeconds));
            return this;
        }

        public StealthSettings WithDistraction(float range, float noise, float cooldown)
        {
            ThrowRange = Positive(range, nameof(range));
            LureNoise = Positive(noise, nameof(noise));
            LureCooldown = Positive(cooldown, nameof(cooldown));
            return this;
        }

        private static float Positive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
            }

            return value;
        }

        private static float Fraction(float value, string name)
        {
            if (value > 1f)
            {
                throw new ArgumentOutOfRangeException(name, value, "A multiplier may not exceed one.");
            }

            return Positive(value, name);
        }
    }
}

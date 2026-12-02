using System;

namespace Stilargo.Core.Injuries
{
    /// <summary>
    /// Tunable injury values, loaded from <c>Injuries.json</c>. Defaults match the shipped file; every setter validates.
    /// </summary>
    public sealed class InjurySettings
    {
        public const float DefaultLightlyInjuredBelowHealthFraction = 0.75f;
        public const float DefaultInjuredBelowHealthFraction = 0.4f;
        public const float DefaultBleedOutSeconds = 30f;
        public const float DefaultRescuedHealthFraction = 0.25f;
        public const float DefaultArmInjuryHitChanceMultiplier = 0.85f;
        public const float DefaultLegInjuryMoveSpeedMultiplier = 0.7f;
        public const float DefaultLightInjuryHealingHealthPerSecond = 1f;
        public const float DefaultFirstAidRangeMetres = 2.5f;
        public const float DefaultFirstAidBleedMultiplier = 0.5f;
        public const float DefaultFirstAidBleedReductionPerMedicalLevel = 0.03f;
        public const float DefaultMinFirstAidBleedMultiplier = 0.2f;
        public const float DefaultCarryPickUpRangeMetres = 2.5f;
        public const float DefaultCarrierMoveSpeedMultiplier = 0.6f;
        public const float DefaultRescueRadiusMetres = 4f;

        /// <summary>Below this share of health a soldier is lightly injured.</summary>
        public float LightlyInjuredBelowHealthFraction { get; private set; } = DefaultLightlyInjuredBelowHealthFraction;

        /// <summary>Below this share of health a soldier is injured (arm or leg).</summary>
        public float InjuredBelowHealthFraction { get; private set; } = DefaultInjuredBelowHealthFraction;

        /// <summary>How long a downed soldier lasts without help before dying.</summary>
        public float BleedOutSeconds { get; private set; } = DefaultBleedOutSeconds;

        /// <summary>Share of health a downed soldier has after being carried to safety.</summary>
        public float RescuedHealthFraction { get; private set; } = DefaultRescuedHealthFraction;

        public float ArmInjuryHitChanceMultiplier { get; private set; } = DefaultArmInjuryHitChanceMultiplier;

        public float LegInjuryMoveSpeedMultiplier { get; private set; } = DefaultLegInjuryMoveSpeedMultiplier;

        public float LightInjuryHealingHealthPerSecond { get; private set; } = DefaultLightInjuryHealingHealthPerSecond;

        public float FirstAidRangeMetres { get; private set; } = DefaultFirstAidRangeMetres;

        /// <summary>How fast a downed soldier bleeds while a teammate with Medical 0 helps, as a share of normal.</summary>
        public float FirstAidBleedMultiplier { get; private set; } = DefaultFirstAidBleedMultiplier;

        public float FirstAidBleedReductionPerMedicalLevel { get; private set; } = DefaultFirstAidBleedReductionPerMedicalLevel;

        public float MinFirstAidBleedMultiplier { get; private set; } = DefaultMinFirstAidBleedMultiplier;

        public float CarryPickUpRangeMetres { get; private set; } = DefaultCarryPickUpRangeMetres;

        public float CarrierMoveSpeedMultiplier { get; private set; } = DefaultCarrierMoveSpeedMultiplier;

        /// <summary>How close to a claimed house's door a carried soldier must come to be saved.</summary>
        public float RescueRadiusMetres { get; private set; } = DefaultRescueRadiusMetres;

        public InjurySettings WithThresholds(float lightlyInjuredBelow, float injuredBelow)
        {
            RequireFraction(lightlyInjuredBelow, nameof(lightlyInjuredBelow));
            RequireFraction(injuredBelow, nameof(injuredBelow));
            if (!(injuredBelow > 0f && injuredBelow < lightlyInjuredBelow))
            {
                throw new ArgumentOutOfRangeException(nameof(injuredBelow), injuredBelow, "Thresholds need 0 < injured < lightly injured <= 1.");
            }

            LightlyInjuredBelowHealthFraction = lightlyInjuredBelow;
            InjuredBelowHealthFraction = injuredBelow;
            return this;
        }

        public InjurySettings WithDowned(float bleedOutSeconds, float rescuedHealthFraction)
        {
            BleedOutSeconds = RequirePositive(bleedOutSeconds, nameof(bleedOutSeconds));
            RequireFraction(rescuedHealthFraction, nameof(rescuedHealthFraction));
            RescuedHealthFraction = RequirePositive(rescuedHealthFraction, nameof(rescuedHealthFraction));
            return this;
        }

        public InjurySettings WithPenalties(float armHitChanceMultiplier, float legMoveSpeedMultiplier, float lightHealingPerSecond)
        {
            ArmInjuryHitChanceMultiplier = RequireMultiplier(armHitChanceMultiplier, nameof(armHitChanceMultiplier));
            LegInjuryMoveSpeedMultiplier = RequireMultiplier(legMoveSpeedMultiplier, nameof(legMoveSpeedMultiplier));
            if (!(lightHealingPerSecond >= 0f) || float.IsInfinity(lightHealingPerSecond))
            {
                throw new ArgumentOutOfRangeException(nameof(lightHealingPerSecond), lightHealingPerSecond, "Healing must be zero or more and finite.");
            }

            LightInjuryHealingHealthPerSecond = lightHealingPerSecond;
            return this;
        }

        /// <param name="bleedMultiplier">Bleed rate under first aid by a Medical 0 teammate.</param>
        /// <param name="reductionPerMedicalLevel">How much each Medical level lowers that rate.</param>
        /// <param name="minBleedMultiplier">The lowest rate first aid can reach.</param>
        public InjurySettings WithFirstAidBleeding(float bleedMultiplier, float reductionPerMedicalLevel, float minBleedMultiplier)
        {
            RequireFraction(bleedMultiplier, nameof(bleedMultiplier));
            RequireFraction(reductionPerMedicalLevel, nameof(reductionPerMedicalLevel));
            RequireFraction(minBleedMultiplier, nameof(minBleedMultiplier));
            if (minBleedMultiplier > bleedMultiplier)
            {
                throw new ArgumentOutOfRangeException(nameof(minBleedMultiplier), minBleedMultiplier, "The lowest bleed rate must not be above the first aid rate.");
            }

            FirstAidBleedMultiplier = bleedMultiplier;
            FirstAidBleedReductionPerMedicalLevel = reductionPerMedicalLevel;
            MinFirstAidBleedMultiplier = minBleedMultiplier;
            return this;
        }

        public InjurySettings WithRanges(float firstAidMetres, float carryPickUpMetres, float rescueRadiusMetres)
        {
            FirstAidRangeMetres = RequirePositive(firstAidMetres, nameof(firstAidMetres));
            CarryPickUpRangeMetres = RequirePositive(carryPickUpMetres, nameof(carryPickUpMetres));
            RescueRadiusMetres = RequirePositive(rescueRadiusMetres, nameof(rescueRadiusMetres));
            return this;
        }

        public InjurySettings WithCarrierMoveSpeed(float multiplier)
        {
            CarrierMoveSpeedMultiplier = RequireMultiplier(multiplier, nameof(multiplier));
            return this;
        }

        private static void RequireFraction(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be in [0, 1].");
            }
        }

        private static float RequireMultiplier(float value, string name)
        {
            if (!(value > 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be above 0 and at most 1.");
            }

            return value;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
            }

            return value;
        }
    }
}

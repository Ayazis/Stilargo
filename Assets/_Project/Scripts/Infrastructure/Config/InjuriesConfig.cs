using System;
using Stilargo.Core.Injuries;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Injuries.json</c>. Defaults match a new <see cref="InjurySettings"/>.</summary>
    [Serializable]
    public sealed class InjuriesConfig
    {
        public const string FileName = "Injuries.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float lightlyInjuredBelowHealthFraction = InjurySettings.DefaultLightlyInjuredBelowHealthFraction;
        [SerializeField] private float injuredBelowHealthFraction = InjurySettings.DefaultInjuredBelowHealthFraction;
        [SerializeField] private float bleedOutSeconds = InjurySettings.DefaultBleedOutSeconds;
        [SerializeField] private float rescuedHealthFraction = InjurySettings.DefaultRescuedHealthFraction;
        [SerializeField] private float armInjuryHitChanceMultiplier = InjurySettings.DefaultArmInjuryHitChanceMultiplier;
        [SerializeField] private float legInjuryMoveSpeedMultiplier = InjurySettings.DefaultLegInjuryMoveSpeedMultiplier;
        [SerializeField] private float lightInjuryHealingHealthPerSecond = InjurySettings.DefaultLightInjuryHealingHealthPerSecond;
        [SerializeField] private float firstAidRangeMetres = InjurySettings.DefaultFirstAidRangeMetres;
        [SerializeField] private float firstAidBleedMultiplier = InjurySettings.DefaultFirstAidBleedMultiplier;
        [SerializeField] private float firstAidBleedReductionPerMedicalLevel = InjurySettings.DefaultFirstAidBleedReductionPerMedicalLevel;
        [SerializeField] private float minFirstAidBleedMultiplier = InjurySettings.DefaultMinFirstAidBleedMultiplier;
        [SerializeField] private float carryPickUpRangeMetres = InjurySettings.DefaultCarryPickUpRangeMetres;
        [SerializeField] private float carrierMoveSpeedMultiplier = InjurySettings.DefaultCarrierMoveSpeedMultiplier;
        [SerializeField] private float rescueRadiusMetres = InjurySettings.DefaultRescueRadiusMetres;

        public static InjurySettings Load()
        {
            return ConfigFile.Read<InjuriesConfig>(FileName).ToSettings();
        }

        public InjurySettings ToSettings()
        {
            try
            {
                return new InjurySettings()
                    .WithThresholds(lightlyInjuredBelowHealthFraction, injuredBelowHealthFraction)
                    .WithDowned(bleedOutSeconds, rescuedHealthFraction)
                    .WithPenalties(armInjuryHitChanceMultiplier, legInjuryMoveSpeedMultiplier, lightInjuryHealingHealthPerSecond)
                    .WithFirstAidBleeding(firstAidBleedMultiplier, firstAidBleedReductionPerMedicalLevel, minFirstAidBleedMultiplier)
                    .WithRanges(firstAidRangeMetres, carryPickUpRangeMetres, rescueRadiusMetres)
                    .WithCarrierMoveSpeed(carrierMoveSpeedMultiplier);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

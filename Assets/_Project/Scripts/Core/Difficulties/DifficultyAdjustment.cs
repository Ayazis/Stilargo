using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Core.Scenarios;

namespace Stilargo.Core.Difficulties
{
    /// <summary>Applies a <see cref="DifficultyLevel"/> to the freshly loaded settings of a match.</summary>
    public static class DifficultyAdjustment
    {
        private const int FewestMutantsPerWave = 1;

        public static void Apply(DifficultyLevel level, MutantSettings mutants)
        {
            // A mutant must be able to see what it can reach.
            float sightRange = Math.Max(mutants.AttackRangeMetres, mutants.SightRangeMetres * level.SightRangeMultiplier);
            mutants
                .WithBody(mutants.MaxHealth, mutants.MoveSpeedMetresPerSecond, sightRange)
                .WithAttack(mutants.AttackRangeMetres, mutants.DamagePerHit * level.MutantDamageMultiplier, mutants.SecondsBetweenAttacks)
                .WithDetection(
                    mutants.CloseAwarenessMetres,
                    mutants.DetectionSeconds * level.NoticeTimeMultiplier,
                    mutants.SearchSeconds * level.DistractionTimeMultiplier);
        }

        public static void Apply(DifficultyLevel level, CombatSettings combat)
        {
            combat.Player.IsInvulnerable = level.IsPlayerInvulnerable;
        }

        /// <summary>
        /// Turns god mode on as soon as it is picked. The other numbers wait for the next match, and so does losing god mode.
        /// </summary>
        public static void ApplyProtection(DifficultyChoice choice, CombatSettings combat, PharmacySettings pharmacy)
        {
            combat.Player.IsInvulnerable = choice.Current.IsPlayerInvulnerable || choice.Picked.IsPlayerInvulnerable;
            pharmacy.IsCompanionStable = choice.Current.IsCompanionStable || choice.Picked.IsCompanionStable;
        }

        public static void Apply(DifficultyLevel level, PharmacySettings pharmacy)
        {
            pharmacy.IsCompanionStable = level.IsCompanionStable;

            LightSettings light = pharmacy.Flashlight;
            light.WithNotice(light.NoticeRangeMetres, light.NoticeSeconds * level.NoticeTimeMultiplier);

            SiegeSettings siege = pharmacy.Siege;
            int mutantsPerWave = Math.Max(FewestMutantsPerWave, siege.MutantsPerWave + level.ExtraMutantsPerWave);
            siege.WithWaves(siege.WaveCount, mutantsPerWave, siege.SecondsBetweenWaves);

            pharmacy
                .WithMutantInspecting(pharmacy.MutantInspectSeconds * level.DistractionTimeMultiplier)
                .WithCompanionDecline(pharmacy.CompanionSecondsPerStage * level.CompanionTimeMultiplier);
        }
    }
}

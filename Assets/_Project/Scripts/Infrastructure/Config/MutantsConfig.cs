using System;
using Stilargo.Core.Mutants;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    [Serializable]
    public sealed class MutantsConfig
    {
        public const string FileName = "Mutants.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int minGroupSize = MutantSettings.DefaultMinGroupSize;
        [SerializeField] private int maxGroupSize = MutantSettings.DefaultMaxGroupSize;
        [SerializeField] private float maxHealth = MutantSettings.DefaultMaxHealth;
        [SerializeField] private float moveSpeedMetresPerSecond = MutantSettings.DefaultMoveSpeedMetresPerSecond;
        [SerializeField] private float sightRangeMetres = MutantSettings.DefaultSightRangeMetres;
        [SerializeField] private float attackRangeMetres = MutantSettings.DefaultAttackRangeMetres;
        [SerializeField] private float damagePerHit = MutantSettings.DefaultDamagePerHit;
        [SerializeField] private float secondsBetweenAttacks = MutantSettings.DefaultSecondsBetweenAttacks;
        [SerializeField] private float hitChance = MutantSettings.DefaultHitChance;
        [SerializeField] private int startGroupCount = MutantSettings.DefaultStartGroupCount;
        [SerializeField] private int endGroupCount = MutantSettings.DefaultEndGroupCount;
        [SerializeField] private float thinOutMinutes = MutantSettings.DefaultThinOutMinutes;
        [SerializeField] private float spawnIntervalSeconds = MutantSettings.DefaultSpawnIntervalSeconds;
        [SerializeField] private float minSpawnDistanceFromSoldiersMetres = MutantSettings.DefaultMinSpawnDistanceFromSoldiersMetres;
        [SerializeField] private float wanderRadiusMetres = MutantSettings.DefaultWanderRadiusMetres;
        [SerializeField] private float wanderPauseSeconds = MutantSettings.DefaultWanderPauseSeconds;
        [SerializeField] private float homeDriftMetres = MutantSettings.DefaultHomeDriftMetres;
        [SerializeField] private float viewAngleDegrees = MutantSettings.DefaultViewAngleDegrees;
        [SerializeField] private float alertMemorySeconds = MutantSettings.DefaultAlertMemorySeconds;
        [SerializeField] private float provokedMemorySeconds = MutantSettings.DefaultProvokedMemorySeconds;
        [SerializeField] private float eyeHeightMetres = MutantSettings.DefaultEyeHeightMetres;
        [SerializeField] private float closeAwarenessMetres = MutantSettings.DefaultCloseAwarenessMetres;
        [SerializeField] private float detectionSeconds = MutantSettings.DefaultDetectionSeconds;
        [SerializeField] private float searchSeconds = MutantSettings.DefaultSearchSeconds;
        [SerializeField] private float gunshotRadiusMetres = MutantSettings.DefaultGunshotRadiusMetres;
        [SerializeField] private float obstructedNoiseFraction = MutantSettings.DefaultObstructedNoiseFraction;
        [SerializeField] private float noiseSuspicion = MutantSettings.DefaultNoiseSuspicion;
        [SerializeField] private float housePatrolMetres = MutantSettings.DefaultHousePatrolMetres;
        [SerializeField] private float knockOutSeconds = MutantSettings.DefaultKnockOutSeconds;
        [SerializeField] private float loseTrackSeconds = MutantSettings.DefaultLoseTrackSeconds;

        [SerializeField] private float wanderSpeedMetresPerSecond = MutantSettings.DefaultWanderSpeedMetresPerSecond;
        [SerializeField] private float turnDegreesPerSecond = MutantSettings.DefaultTurnDegreesPerSecond;
        [SerializeField] private float hitReactionCooldownSeconds = MutantSettings.DefaultHitReactionCooldownSeconds;
        [SerializeField] private float corpseSeconds = MutantSettings.DefaultCorpseSeconds;

        [SerializeField] private MutantBodiesEntry bodies = new MutantBodiesEntry();

        public static MutantSettings Load()
        {
            return ConfigFile.Read<MutantsConfig>(FileName).ToSettings();
        }

        public MutantSettings ToSettings()
        {
            try
            {
                // Body before attack: the attack range is checked against the sight range.
                return new MutantSettings()
                    .WithGroupSize(minGroupSize, maxGroupSize)
                    .WithBody(maxHealth, moveSpeedMetresPerSecond, sightRangeMetres)
                    .WithAttack(attackRangeMetres, damagePerHit, secondsBetweenAttacks)
                    .WithHitChance(hitChance)
                    .WithPopulation(startGroupCount, endGroupCount, thinOutMinutes)
                    .WithSpawning(spawnIntervalSeconds, minSpawnDistanceFromSoldiersMetres)
                    .WithWander(wanderRadiusMetres, wanderPauseSeconds)
                    .WithHomeDrift(homeDriftMetres)
                    .WithSenses(viewAngleDegrees, alertMemorySeconds, provokedMemorySeconds)
                    .WithEyeHeight(eyeHeightMetres)
                    .WithDetection(closeAwarenessMetres, detectionSeconds, searchSeconds)
                    .WithHearing(gunshotRadiusMetres, obstructedNoiseFraction, noiseSuspicion)
                    .WithHousePatrol(housePatrolMetres)
                    .WithKnockOutDuration(knockOutSeconds)
                    .WithLoseTrack(loseTrackSeconds)
                    .WithIdleMovement(wanderSpeedMetresPerSecond, turnDegreesPerSecond)
                    .WithFeedback(hitReactionCooldownSeconds, corpseSeconds)
                    .WithBodies(bodies.ToSettings());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

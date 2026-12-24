using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>Tunable numbers for the street mutants: group sizes, body, melee attack, population and wandering.</summary>
    public sealed class MutantSettings
    {
        public const int DefaultMinGroupSize = 2;
        public const int DefaultMaxGroupSize = 4;
        public const float DefaultMaxHealth = 60f;
        public const float DefaultMoveSpeedMetresPerSecond = 1.2f;
        public const float DefaultSightRangeMetres = 25f;
        public const float DefaultAttackRangeMetres = 1.8f;
        public const float DefaultDamagePerHit = 85f;
        public const float DefaultSecondsBetweenAttacks = 1.2f;
        public const float DefaultHitChance = 0.8f;
        public const int DefaultStartGroupCount = 5;
        public const int DefaultEndGroupCount = 1;
        public const float DefaultThinOutMinutes = 12f;
        public const float DefaultSpawnIntervalSeconds = 20f;
        public const float DefaultMinSpawnDistanceFromSoldiersMetres = 45f;
        public const float DefaultWanderRadiusMetres = 30f;
        public const float DefaultWanderPauseSeconds = 4f;

        private const float SecondsPerMinute = 60f;

        public int MinGroupSize { get; private set; } = DefaultMinGroupSize;
        public int MaxGroupSize { get; private set; } = DefaultMaxGroupSize;
        public float MaxHealth { get; private set; } = DefaultMaxHealth;
        public float MoveSpeedMetresPerSecond { get; private set; } = DefaultMoveSpeedMetresPerSecond;
        public float SightRangeMetres { get; private set; } = DefaultSightRangeMetres;
        public float AttackRangeMetres { get; private set; } = DefaultAttackRangeMetres;
        public float DamagePerHit { get; private set; } = DefaultDamagePerHit;
        public float SecondsBetweenAttacks { get; private set; } = DefaultSecondsBetweenAttacks;
        public float HitChance { get; private set; } = DefaultHitChance;
        public int StartGroupCount { get; private set; } = DefaultStartGroupCount;
        public int EndGroupCount { get; private set; } = DefaultEndGroupCount;
        public float ThinOutMinutes { get; private set; } = DefaultThinOutMinutes;
        public float SpawnIntervalSeconds { get; private set; } = DefaultSpawnIntervalSeconds;
        public float MinSpawnDistanceFromSoldiersMetres { get; private set; } = DefaultMinSpawnDistanceFromSoldiersMetres;
        public float WanderRadiusMetres { get; private set; } = DefaultWanderRadiusMetres;
        public float WanderPauseSeconds { get; private set; } = DefaultWanderPauseSeconds;

        public float ThinOutSeconds => ThinOutMinutes * SecondsPerMinute;

        public MutantSettings WithGroupSize(int min, int max)
        {
            RequirePositive(min, nameof(min));
            if (max < min)
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "Max group size must be at least the min group size.");
            }

            MinGroupSize = min;
            MaxGroupSize = max;
            return this;
        }

        public MutantSettings WithBody(float maxHealth, float moveSpeedMetresPerSecond, float sightRangeMetres)
        {
            RequirePositive(maxHealth, nameof(maxHealth));
            RequirePositive(moveSpeedMetresPerSecond, nameof(moveSpeedMetresPerSecond));
            RequirePositive(sightRangeMetres, nameof(sightRangeMetres));
            if (sightRangeMetres < AttackRangeMetres)
            {
                throw new ArgumentOutOfRangeException(nameof(sightRangeMetres), sightRangeMetres, "Sight range must be at least the attack range.");
            }

            MaxHealth = maxHealth;
            MoveSpeedMetresPerSecond = moveSpeedMetresPerSecond;
            SightRangeMetres = sightRangeMetres;
            return this;
        }

        public MutantSettings WithAttack(float rangeMetres, float damagePerHit, float secondsBetweenAttacks)
        {
            RequirePositive(rangeMetres, nameof(rangeMetres));
            RequirePositive(damagePerHit, nameof(damagePerHit));
            RequireNonNegative(secondsBetweenAttacks, nameof(secondsBetweenAttacks));
            if (rangeMetres > SightRangeMetres)
            {
                throw new ArgumentOutOfRangeException(nameof(rangeMetres), rangeMetres, "Attack range must not exceed the sight range.");
            }

            AttackRangeMetres = rangeMetres;
            DamagePerHit = damagePerHit;
            SecondsBetweenAttacks = secondsBetweenAttacks;
            return this;
        }

        public MutantSettings WithHitChance(float hitChance)
        {
            if (!(hitChance >= 0f && hitChance <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(hitChance), hitChance, "Hit chance must be in [0, 1].");
            }

            HitChance = hitChance;
            return this;
        }

        public MutantSettings WithPopulation(int startGroupCount, int endGroupCount, float thinOutMinutes)
        {
            RequireNonNegative(startGroupCount, nameof(startGroupCount));
            RequireNonNegative(endGroupCount, nameof(endGroupCount));
            RequirePositive(thinOutMinutes, nameof(thinOutMinutes));
            StartGroupCount = startGroupCount;
            EndGroupCount = endGroupCount;
            ThinOutMinutes = thinOutMinutes;
            return this;
        }

        public MutantSettings WithSpawning(float spawnIntervalSeconds, float minSpawnDistanceFromSoldiersMetres)
        {
            RequireNonNegative(spawnIntervalSeconds, nameof(spawnIntervalSeconds));
            RequireNonNegative(minSpawnDistanceFromSoldiersMetres, nameof(minSpawnDistanceFromSoldiersMetres));
            SpawnIntervalSeconds = spawnIntervalSeconds;
            MinSpawnDistanceFromSoldiersMetres = minSpawnDistanceFromSoldiersMetres;
            return this;
        }

        public MutantSettings WithWander(float radiusMetres, float pauseSeconds)
        {
            RequirePositive(radiusMetres, nameof(radiusMetres));
            RequireNonNegative(pauseSeconds, nameof(pauseSeconds));
            WanderRadiusMetres = radiusMetres;
            WanderPauseSeconds = pauseSeconds;
            return this;
        }

        public const float DefaultHomeDriftMetres = 10f;

        /// <summary>How far a group's home moves towards the nearest soldier at each wander stop, so groups roam the town.</summary>
        public float HomeDriftMetres { get; private set; } = DefaultHomeDriftMetres;

        public MutantSettings WithHomeDrift(float metres)
        {
            RequireNonNegative(metres, nameof(metres));
            HomeDriftMetres = metres;
            return this;
        }

        public const float DefaultViewAngleDegrees = 120f;
        public const float DefaultAlertMemorySeconds = 4f;
        public const float DefaultProvokedMemorySeconds = 12f;
        public const float DefaultEyeHeightMetres = 1.6f;
        public const float DefaultCloseAwarenessMetres = 1f;
        public const float DefaultDetectionSeconds = 1.6f;
        public const float DefaultSearchSeconds = 10f;
        public const float DefaultGunshotRadiusMetres = 40f;
        public const float DefaultObstructedNoiseFraction = 0.45f;
        public const float DefaultNoiseSuspicion = 0.35f;
        public const float DefaultHousePatrolMetres = 3f;
        public const float DefaultKnockOutSeconds = 30f;

        private const float FullCircleDegrees = 360f;

        /// <summary>How wide a calm mutant looks ahead, in degrees across; prey outside it goes unnoticed.</summary>
        public float ViewAngleDegrees { get; private set; } = DefaultViewAngleDegrees;

        /// <summary>How long a mutant keeps watching all around after it last saw prey.</summary>
        public float AlertMemorySeconds { get; private set; } = DefaultAlertMemorySeconds;

        /// <summary>How long a mutant that was shot at also goes after soldiers inside buildings.</summary>
        public float ProvokedMemorySeconds { get; private set; } = DefaultProvokedMemorySeconds;

        /// <summary>How high a mutant's eyes are: obstacles at least this tall block its view.</summary>
        public float EyeHeightMetres { get; private set; } = DefaultEyeHeightMetres;

        public float CloseAwarenessMetres { get; private set; } = DefaultCloseAwarenessMetres;
        public float DetectionSeconds { get; private set; } = DefaultDetectionSeconds;
        public float SearchSeconds { get; private set; } = DefaultSearchSeconds;
        public float GunshotRadiusMetres { get; private set; } = DefaultGunshotRadiusMetres;
        public float ObstructedNoiseFraction { get; private set; } = DefaultObstructedNoiseFraction;
        public float NoiseSuspicion { get; private set; } = DefaultNoiseSuspicion;
        public float HousePatrolMetres { get; private set; } = DefaultHousePatrolMetres;
        public float KnockOutSeconds { get; private set; } = DefaultKnockOutSeconds;

        public MutantSettings WithKnockOutDuration(float seconds)
        {
            RequirePositive(seconds, nameof(seconds));
            KnockOutSeconds = seconds;
            return this;
        }

        public MutantSettings WithDetection(float closeAwarenessMetres, float detectionSeconds, float searchSeconds)
        {
            RequireNonNegative(closeAwarenessMetres, nameof(closeAwarenessMetres));
            RequirePositive(detectionSeconds, nameof(detectionSeconds));
            RequirePositive(searchSeconds, nameof(searchSeconds));
            CloseAwarenessMetres = closeAwarenessMetres;
            DetectionSeconds = detectionSeconds;
            SearchSeconds = searchSeconds;
            return this;
        }

        /// <summary>How long a mutant bends over the spot a noise came from before it looks round; none in a normal match.</summary>
        public float InspectSeconds { get; private set; }

        public MutantSettings WithInspecting(float seconds)
        {
            RequireNonNegative(seconds, nameof(seconds));
            InspectSeconds = seconds;
            return this;
        }

        public const float DefaultLoseTrackSeconds = 6f;

        /// <summary>How long after it last saw prey a mutant still counts as tracking it, e.g. enough to bash a door after it.</summary>
        public float LoseTrackSeconds { get; private set; } = DefaultLoseTrackSeconds;

        public MutantSettings WithLoseTrack(float seconds)
        {
            RequireNonNegative(seconds, nameof(seconds));
            LoseTrackSeconds = seconds;
            return this;
        }

        public MutantSettings WithHearing(float gunshotRadiusMetres, float obstructedNoiseFraction, float noiseSuspicion)
        {
            RequireNonNegative(gunshotRadiusMetres, nameof(gunshotRadiusMetres));
            if (!(obstructedNoiseFraction >= 0f && obstructedNoiseFraction <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(obstructedNoiseFraction));
            }

            if (!(noiseSuspicion >= 0f && noiseSuspicion < 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(noiseSuspicion));
            }

            GunshotRadiusMetres = gunshotRadiusMetres;
            ObstructedNoiseFraction = obstructedNoiseFraction;
            NoiseSuspicion = noiseSuspicion;
            return this;
        }

        /// <summary>Zero disables the two opening patrols.</summary>
        public MutantSettings WithHousePatrol(float metres)
        {
            RequireNonNegative(metres, nameof(metres));
            HousePatrolMetres = metres;
            return this;
        }

        public MutantSettings WithSenses(float viewAngleDegrees, float alertMemorySeconds, float provokedMemorySeconds)
        {
            if (!(viewAngleDegrees > 0f && viewAngleDegrees <= FullCircleDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(viewAngleDegrees), viewAngleDegrees, "View angle must be in (0, 360] degrees.");
            }

            RequireNonNegative(alertMemorySeconds, nameof(alertMemorySeconds));
            RequireNonNegative(provokedMemorySeconds, nameof(provokedMemorySeconds));
            ViewAngleDegrees = viewAngleDegrees;
            AlertMemorySeconds = alertMemorySeconds;
            ProvokedMemorySeconds = provokedMemorySeconds;
            return this;
        }

        public MutantSettings WithEyeHeight(float metres)
        {
            RequirePositive(metres, nameof(metres));
            EyeHeightMetres = metres;
            return this;
        }

        public const float DefaultWanderSpeedMetresPerSecond = 0.6f;
        public const float DefaultTurnDegreesPerSecond = 180f;
        public const float DefaultHitReactionCooldownSeconds = 2f;
        public const float DefaultCorpseSeconds = 8f;

        /// <summary>How fast a mutant shambles while it has no prey; it chases at <see cref="MoveSpeedMetresPerSecond"/>.</summary>
        public float WanderSpeedMetresPerSecond { get; private set; } = DefaultWanderSpeedMetresPerSecond;

        /// <summary>How fast a standing mutant turns to face what it attacks.</summary>
        public float TurnDegreesPerSecond { get; private set; } = DefaultTurnDegreesPerSecond;

        /// <summary>The least time between two flinches, so steady fire does not freeze a mutant in one.</summary>
        public float HitReactionCooldownSeconds { get; private set; } = DefaultHitReactionCooldownSeconds;

        /// <summary>How long a dead mutant lies before it sinks away.</summary>
        public float CorpseSeconds { get; private set; } = DefaultCorpseSeconds;

        /// <summary>What happens around the bodies of silently felled mutants.</summary>
        public BodySettings Bodies { get; private set; } = new BodySettings();

        /// <summary>Set the sight range first: a body on the ground is never noticed from further away than a standing human.</summary>
        public MutantSettings WithBodies(BodySettings bodies)
        {
            if (bodies == null)
            {
                throw new ArgumentNullException(nameof(bodies));
            }

            if (bodies.SightMetres > SightRangeMetres)
            {
                throw new ArgumentOutOfRangeException(nameof(bodies), bodies.SightMetres, $"Bodies can't be seen from beyond the sight range of {SightRangeMetres:0.#} m.");
            }

            Bodies = bodies;
            return this;
        }

        public MutantSettings WithIdleMovement(float wanderSpeedMetresPerSecond, float turnDegreesPerSecond)
        {
            RequirePositive(wanderSpeedMetresPerSecond, nameof(wanderSpeedMetresPerSecond));
            RequirePositive(turnDegreesPerSecond, nameof(turnDegreesPerSecond));
            WanderSpeedMetresPerSecond = wanderSpeedMetresPerSecond;
            TurnDegreesPerSecond = turnDegreesPerSecond;
            return this;
        }

        public MutantSettings WithFeedback(float hitReactionCooldownSeconds, float corpseSeconds)
        {
            RequireNonNegative(hitReactionCooldownSeconds, nameof(hitReactionCooldownSeconds));
            RequireNonNegative(corpseSeconds, nameof(corpseSeconds));
            HitReactionCooldownSeconds = hitReactionCooldownSeconds;
            CorpseSeconds = corpseSeconds;
            return this;
        }

        /// <summary>The melee "weapon" the combat code swings for a mutant.</summary>
        public WeaponSettings ToWeaponSettings()
        {
            return new WeaponSettings(DamagePerHit, AttackRangeMetres, SecondsBetweenAttacks).WithHitChance(HitChance);
        }

        /// <summary>Health, attack and sight in the shape the combat code uses for soldiers.</summary>
        public UnitSideSettings ToUnitSideSettings()
        {
            return new UnitSideSettings(MaxHealth, ToWeaponSettings(), SightRangeMetres);
        }

        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }
        }

        private static void RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must not be negative.");
            }
        }
    }
}

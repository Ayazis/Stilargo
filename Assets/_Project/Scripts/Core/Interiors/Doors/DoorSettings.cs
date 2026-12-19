using System;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Tunable values from <c>Doors.json</c>: door leaves, barricades, the planks they take and mutants bashing them.</summary>
    public sealed class DoorSettings
    {
        public const float DefaultDoorHitPoints = 40f;
        public const float DefaultBarricadeHitPoints = 300f;
        public const float DefaultBashDamagePerSecond = 12f;
        public const float DefaultBashReachMetres = 1.6f;
        public const float DefaultBashNoiseMetres = 20f;
        public const float DefaultBashNoiseIntervalSeconds = 1.5f;
        public const float DefaultUseReachMetres = 1.5f;
        public const float DefaultDoorNoiseMetres = 3f;
        public const float DefaultSwingSeconds = 0.6f;
        public const float DefaultMarkerRangeMetres = 8f;
        public const int DefaultPlanksPerBarricade = 2;
        public const float DefaultBarricadeSeconds = 8f;
        public const float DefaultTearDownSeconds = 4f;
        public const float DefaultBarricadeNoiseMetres = 12f;
        public const float DefaultPlankChancePerChest = 0.5f;
        public const float DefaultDamagedLookBelowHealthShare = 0.5f;

        /// <summary>How outside doors stand when the match starts; inside doors always start open.</summary>
        public DoorState OutsideDoorsStart { get; private set; } = DoorState.Closed;

        /// <summary>Damage a closed door takes before it breaks and stays open for good.</summary>
        public float DoorHitPoints { get; private set; } = DefaultDoorHitPoints;

        /// <summary>Damage a barricade absorbs before the door behind it takes any.</summary>
        public float BarricadeHitPoints { get; private set; } = DefaultBarricadeHitPoints;

        public float BashDamagePerSecond { get; private set; } = DefaultBashDamagePerSecond;

        /// <summary>How close to a shut doorway a blocked mutant must stand to bash it.</summary>
        public float BashReachMetres { get; private set; } = DefaultBashReachMetres;

        public float BashNoiseMetres { get; private set; } = DefaultBashNoiseMetres;

        public float BashNoiseIntervalSeconds { get; private set; } = DefaultBashNoiseIntervalSeconds;

        /// <summary>How close a soldier must stand to open, close or barricade a door.</summary>
        public float UseReachMetres { get; private set; } = DefaultUseReachMetres;

        public float DoorNoiseMetres { get; private set; } = DefaultDoorNoiseMetres;

        public float SwingSeconds { get; private set; } = DefaultSwingSeconds;

        /// <summary>Doors further than this from the selected soldier show no buttons.</summary>
        public float MarkerRangeMetres { get; private set; } = DefaultMarkerRangeMetres;

        public int PlanksPerBarricade { get; private set; } = DefaultPlanksPerBarricade;

        public float BarricadeSeconds { get; private set; } = DefaultBarricadeSeconds;

        public float TearDownSeconds { get; private set; } = DefaultTearDownSeconds;

        public float BarricadeNoiseMetres { get; private set; } = DefaultBarricadeNoiseMetres;

        /// <summary>Chance that a low chest holds a plank instead of a bottle; the house always holds one barricade's worth.</summary>
        public float PlankChancePerChest { get; private set; } = DefaultPlankChancePerChest;

        /// <summary>Below this share of its health a door shows its damaged leaf.</summary>
        public float DamagedLookBelowHealthShare { get; private set; } = DefaultDamagedLookBelowHealthShare;

        public DoorSettings WithDamagedLook(float belowHealthShare)
        {
            if (!(belowHealthShare > 0f) || belowHealthShare > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(belowHealthShare), belowHealthShare, "Must be above 0 and at most 1.");
            }

            DamagedLookBelowHealthShare = belowHealthShare;
            return this;
        }

        public DoorSettings WithOutsideDoorsStart(DoorState state)
        {
            if (state == DoorState.Broken)
            {
                throw new ArgumentOutOfRangeException(nameof(state), state, "Outside doors start open or closed.");
            }

            OutsideDoorsStart = state;
            return this;
        }

        public DoorSettings WithStrength(float doorHitPoints, float barricadeHitPoints)
        {
            DoorHitPoints = Positive(doorHitPoints, nameof(doorHitPoints));
            BarricadeHitPoints = Positive(barricadeHitPoints, nameof(barricadeHitPoints));
            return this;
        }

        public DoorSettings WithBashing(float damagePerSecond, float reachMetres)
        {
            BashDamagePerSecond = Positive(damagePerSecond, nameof(damagePerSecond));
            BashReachMetres = Positive(reachMetres, nameof(reachMetres));
            return this;
        }

        public DoorSettings WithBashNoise(float radiusMetres, float intervalSeconds)
        {
            BashNoiseMetres = Positive(radiusMetres, nameof(radiusMetres));
            BashNoiseIntervalSeconds = Positive(intervalSeconds, nameof(intervalSeconds));
            return this;
        }

        public DoorSettings WithUse(float reachMetres, float noiseMetres, float swingSeconds)
        {
            UseReachMetres = Positive(reachMetres, nameof(reachMetres));
            DoorNoiseMetres = Positive(noiseMetres, nameof(noiseMetres));
            SwingSeconds = Positive(swingSeconds, nameof(swingSeconds));
            return this;
        }

        public DoorSettings WithMarkerRange(float rangeMetres)
        {
            MarkerRangeMetres = Positive(rangeMetres, nameof(rangeMetres));
            return this;
        }

        public DoorSettings WithBarricading(int planks, float buildSeconds, float tearDownSeconds)
        {
            PlanksPerBarricade = planks > 0 ? planks : throw new ArgumentOutOfRangeException(nameof(planks), planks, "Must be positive.");
            BarricadeSeconds = Positive(buildSeconds, nameof(buildSeconds));
            TearDownSeconds = Positive(tearDownSeconds, nameof(tearDownSeconds));
            return this;
        }

        public DoorSettings WithBarricadeNoise(float radiusMetres)
        {
            BarricadeNoiseMetres = Positive(radiusMetres, nameof(radiusMetres));
            return this;
        }

        public DoorSettings WithPlankChance(float chancePerChest)
        {
            if (!(chancePerChest >= 0f) || chancePerChest > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(chancePerChest), chancePerChest, "Must be between 0 and 1.");
            }

            PlankChancePerChest = chancePerChest;
            return this;
        }

        private static float Positive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be positive.");
        }
    }
}

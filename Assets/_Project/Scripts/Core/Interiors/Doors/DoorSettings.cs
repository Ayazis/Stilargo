using System;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Tunable values from <c>Doors.json</c>: door leaves, barricades, the planks they take and mutants bashing them.</summary>
    public sealed class DoorSettings
    {
        public const float DefaultDoorHitPoints = 40f;
        public const float DefaultForceLockSeconds = 3f;
        public const float DefaultForceLockNoiseMetres = 22f;
        public const float DefaultBarricadeHitPoints = 300f;
        public const float DefaultBashDamagePerSecond = 12f;
        public const float DefaultBashReachMetres = 1.6f;
        public const float DefaultBashNoiseMetres = 20f;
        public const float DefaultBashNoiseIntervalSeconds = 1.5f;
        public const float DefaultUseReachMetres = 1.5f;
        public const float DefaultCloseReachMetres = 2.5f;
        public const float DefaultDoorNoiseMetres = 3f;
        public const float DefaultSwingSeconds = 0.6f;
        public const float DefaultMarkerRangeMetres = 8f;
        public const float DefaultSlamSwingSeconds = 0.2f;
        public const float DefaultSlamNoiseMetres = 8f;
        public const float DefaultBashDelaySeconds = 1.5f;
        public const int DefaultPlanksPerBarricade = 2;
        public const float DefaultBarricadeSeconds = 8f;
        public const float DefaultTearDownSeconds = 4f;
        public const float DefaultBarricadeNoiseMetres = 12f;
        public const float DefaultPlankChancePerChest = 0.5f;
        public const float DefaultDamagedLookBelowHealthShare = 0.5f;
        public const int DefaultWoodPilePlanks = 3;
        public const float DefaultInsideDoorsStartClosedShare = 0.8f;
        public const float DefaultEntranceCloseDelaySeconds = 1.5f;
        public const float DefaultPeekRangeMetres = 12f;
        public const float DefaultPeekViewAngleDegrees = 100f;
        public const float DefaultPeekMaxTurnDegrees = 40f;
        public const float DefaultPeekTurnDegreesPerSecond = 90f;
        public const float DefaultPeekStandOffMetres = 0.7f;
        public const float DefaultPeekCameraHeightMetres = 8f;
        public const float DefaultPeekCameraPitchDegrees = 75f;
        public const float DefaultPeekCameraMoveSeconds = 0.7f;
        public const float DefaultPeekCameraSlideMetres = 1.5f;
        public const float DefaultPeekCameraMinPitchDegrees = 55f;
        public const float DefaultPeekCameraMaxPitchDegrees = 85f;
        public const float DefaultPeekCameraTiltDegreesPerSecond = 40f;

        private const float HalfTurnDegrees = 180f;
        private const float QuarterTurnDegrees = 90f;

        /// <summary>How outside doors stand when the match starts.</summary>
        public DoorState OutsideDoorsStart { get; private set; } = DoorState.Closed;

        /// <summary>The share of the inside doors that is shut when the match starts, 0 to 1.</summary>
        public float InsideDoorsStartClosedShare { get; private set; } = DefaultInsideDoorsStartClosedShare;

        /// <summary>
        /// Seconds after the match starts that the front door swings shut behind the arriving soldiers; 0 starts it shut.
        /// Only matters when outside doors start closed.
        /// </summary>
        public float EntranceCloseDelaySeconds { get; private set; } = DefaultEntranceCloseDelaySeconds;

        /// <summary>Damage a closed door takes before it breaks and stays open for good.</summary>
        public float DoorHitPoints { get; private set; } = DefaultDoorHitPoints;

        /// <summary>Damage a barricade absorbs before the door behind it takes any.</summary>
        public float BarricadeHitPoints { get; private set; } = DefaultBarricadeHitPoints;

        /// <summary>When false (the default) a barricade holds against mutants for good; they can't hurt it or the door behind it.</summary>
        public bool BarricadesCanBreak { get; private set; }

        public float BashDamagePerSecond { get; private set; } = DefaultBashDamagePerSecond;

        /// <summary>How close to a shut doorway a blocked mutant must stand to bash it.</summary>
        public float BashReachMetres { get; private set; } = DefaultBashReachMetres;

        public float BashNoiseMetres { get; private set; } = DefaultBashNoiseMetres;

        public float BashNoiseIntervalSeconds { get; private set; } = DefaultBashNoiseIntervalSeconds;

        /// <summary>How close a soldier must stand to open, close or barricade a door.</summary>
        public float UseReachMetres { get; private set; } = DefaultUseReachMetres;

        /// <summary>
        /// How close a soldier must be to pull an open door shut. Longer than <see cref="UseReachMetres"/>, because the
        /// swung leaf stands well away from the doorway's middle and can be caught from any side.
        /// </summary>
        public float CloseReachMetres { get; private set; } = DefaultCloseReachMetres;

        public DoorSettings WithCloseReach(float metres)
        {
            CloseReachMetres = Positive(metres, nameof(metres));
            return this;
        }

        public float DoorNoiseMetres { get; private set; } = DefaultDoorNoiseMetres;

        public float SwingSeconds { get; private set; } = DefaultSwingSeconds;

        /// <summary>How fast a door swings when someone running through slams it.</summary>
        public float SlamSwingSeconds { get; private set; } = DefaultSlamSwingSeconds;

        /// <summary>A slam is louder than closing a door quietly.</summary>
        public float SlamNoiseMetres { get; private set; } = DefaultSlamNoiseMetres;

        /// <summary>How long a mutant stands at a shut door before its first blow.</summary>
        public float BashDelaySeconds { get; private set; } = DefaultBashDelaySeconds;

        public DoorSettings WithSlam(float swingSeconds, float noiseMetres)
        {
            SlamSwingSeconds = Positive(swingSeconds, nameof(swingSeconds));
            SlamNoiseMetres = Positive(noiseMetres, nameof(noiseMetres));
            return this;
        }

        public DoorSettings WithBashDelay(float seconds)
        {
            BashDelaySeconds = seconds >= 0f && !float.IsInfinity(seconds)
                ? seconds
                : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be zero or positive.");
            return this;
        }

        /// <summary>Doors further than this from the selected soldier show no buttons.</summary>
        public float MarkerRangeMetres { get; private set; } = DefaultMarkerRangeMetres;

        public int PlanksPerBarricade { get; private set; } = DefaultPlanksPerBarricade;

        public float BarricadeSeconds { get; private set; } = DefaultBarricadeSeconds;

        public float TearDownSeconds { get; private set; } = DefaultTearDownSeconds;

        public float BarricadeNoiseMetres { get; private set; } = DefaultBarricadeNoiseMetres;

        /// <summary>Chance that a low chest holds a plank instead of a bottle; the house always holds one barricade's worth.</summary>
        public float PlankChancePerChest { get; private set; } = DefaultPlankChancePerChest;

        /// <summary>Planks in the wood pile of the room the first mutant guards.</summary>
        public int WoodPilePlanks { get; private set; } = DefaultWoodPilePlanks;

        /// <summary>Below this share of its health a door shows its damaged leaf.</summary>
        public float DamagedLookBelowHealthShare { get; private set; } = DefaultDamagedLookBelowHealthShare;

        /// <summary>How far a soldier sees past a shut door while peeking.</summary>
        public float PeekRangeMetres { get; private set; } = DefaultPeekRangeMetres;

        /// <summary>Full width of the view while peeking.</summary>
        public float PeekViewAngleDegrees { get; private set; } = DefaultPeekViewAngleDegrees;

        /// <summary>How far the player can turn the peek to either side of straight ahead.</summary>
        public float PeekMaxTurnDegrees { get; private set; } = DefaultPeekMaxTurnDegrees;

        public float PeekTurnDegreesPerSecond { get; private set; } = DefaultPeekTurnDegreesPerSecond;

        /// <summary>How far in front of the door the soldier kneels while peeking.</summary>
        public float PeekStandOffMetres { get; private set; } = DefaultPeekStandOffMetres;

        /// <summary>How high above the door's floor the camera hangs while peeking.</summary>
        public float PeekCameraHeightMetres { get; private set; } = DefaultPeekCameraHeightMetres;

        /// <summary>The camera's tilt while peeking, in degrees down from the horizon; 90 looks straight down.</summary>
        public float PeekCameraPitchDegrees { get; private set; } = DefaultPeekCameraPitchDegrees;

        /// <summary>How long the camera takes to fly to the peek view when it starts, and back to the player's view when it ends.</summary>
        public float PeekCameraMoveSeconds { get; private set; } = DefaultPeekCameraMoveSeconds;

        /// <summary>How far the peek camera moves sideways when the view is turned all the way.</summary>
        public float PeekCameraSlideMetres { get; private set; } = DefaultPeekCameraSlideMetres;

        /// <summary>The flattest the player can tilt the peek camera, which looks furthest past the door.</summary>
        public float PeekCameraMinPitchDegrees { get; private set; } = DefaultPeekCameraMinPitchDegrees;

        /// <summary>The steepest the player can tilt the peek camera.</summary>
        public float PeekCameraMaxPitchDegrees { get; private set; } = DefaultPeekCameraMaxPitchDegrees;

        public float PeekCameraTiltDegreesPerSecond { get; private set; } = DefaultPeekCameraTiltDegreesPerSecond;

        public DoorSettings WithPeekCameraSlide(float metres)
        {
            PeekCameraSlideMetres = metres >= 0f && !float.IsInfinity(metres)
                ? metres
                : throw new ArgumentOutOfRangeException(nameof(metres), metres, "Must be zero or positive.");
            return this;
        }

        public DoorSettings WithPeekCameraTilt(float minPitchDegrees, float maxPitchDegrees, float degreesPerSecond)
        {
            PeekCameraMinPitchDegrees = Positive(minPitchDegrees, nameof(minPitchDegrees));
            PeekCameraMaxPitchDegrees = maxPitchDegrees >= minPitchDegrees && maxPitchDegrees <= QuarterTurnDegrees
                ? maxPitchDegrees
                : throw new ArgumentOutOfRangeException(nameof(maxPitchDegrees), maxPitchDegrees, "Must be from the minimum pitch up to 90.");
            PeekCameraTiltDegreesPerSecond = Positive(degreesPerSecond, nameof(degreesPerSecond));
            return this;
        }

        public DoorSettings WithPeekCameraMove(float seconds)
        {
            PeekCameraMoveSeconds = seconds >= 0f && !float.IsInfinity(seconds)
                ? seconds
                : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be zero or positive.");
            return this;
        }

        public DoorSettings WithPeekPose(float standOffMetres, float cameraHeightMetres, float cameraPitchDegrees)
        {
            PeekStandOffMetres = Positive(standOffMetres, nameof(standOffMetres));
            PeekCameraHeightMetres = Positive(cameraHeightMetres, nameof(cameraHeightMetres));
            PeekCameraPitchDegrees = cameraPitchDegrees > 0f && cameraPitchDegrees <= QuarterTurnDegrees
                ? cameraPitchDegrees
                : throw new ArgumentOutOfRangeException(nameof(cameraPitchDegrees), cameraPitchDegrees, "Must be above 0 and at most 90.");
            return this;
        }

        public DoorSettings WithPeek(float rangeMetres, float viewAngleDegrees)
        {
            PeekRangeMetres = Positive(rangeMetres, nameof(rangeMetres));
            PeekViewAngleDegrees = Positive(viewAngleDegrees, nameof(viewAngleDegrees)) <= HalfTurnDegrees
                ? viewAngleDegrees
                : throw new ArgumentOutOfRangeException(nameof(viewAngleDegrees), viewAngleDegrees, "Must be at most 180.");
            return this;
        }

        public DoorSettings WithPeekTurning(float maxTurnDegrees, float degreesPerSecond)
        {
            PeekMaxTurnDegrees = maxTurnDegrees >= 0f && maxTurnDegrees <= QuarterTurnDegrees
                ? maxTurnDegrees
                : throw new ArgumentOutOfRangeException(nameof(maxTurnDegrees), maxTurnDegrees, "Must be between 0 and 90.");
            PeekTurnDegreesPerSecond = Positive(degreesPerSecond, nameof(degreesPerSecond));
            return this;
        }

        public DoorSettings WithEntranceCloseDelay(float seconds)
        {
            EntranceCloseDelaySeconds = seconds >= 0f && !float.IsInfinity(seconds)
                ? seconds
                : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be zero or positive.");
            return this;
        }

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

        public DoorSettings WithInsideDoorsStartClosed(float share)
        {
            if (!(share >= 0f) || share > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(share), share, "Must be between 0 and 1.");
            }

            InsideDoorsStartClosedShare = share;
            return this;
        }

        /// <summary>How long a soldier takes to break a locked door open.</summary>
        public float ForceLockSeconds { get; private set; } = DefaultForceLockSeconds;

        /// <summary>How far breaking a locked door open is heard.</summary>
        public float ForceLockNoiseMetres { get; private set; } = DefaultForceLockNoiseMetres;

        public DoorSettings WithLockForcing(float seconds, float noiseMetres)
        {
            ForceLockSeconds = Positive(seconds, nameof(seconds));
            ForceLockNoiseMetres = Positive(noiseMetres, nameof(noiseMetres));
            return this;
        }

        public DoorSettings WithStrength(float doorHitPoints, float barricadeHitPoints)
        {
            DoorHitPoints = Positive(doorHitPoints, nameof(doorHitPoints));
            BarricadeHitPoints = Positive(barricadeHitPoints, nameof(barricadeHitPoints));
            return this;
        }

        public DoorSettings WithBarricadesBreaking(bool canBreak)
        {
            BarricadesCanBreak = canBreak;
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

        public DoorSettings WithWoodPile(int planks)
        {
            WoodPilePlanks = planks > 0 ? planks : throw new ArgumentOutOfRangeException(nameof(planks), planks, "Must be positive.");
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

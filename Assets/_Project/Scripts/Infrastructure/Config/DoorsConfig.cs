using System;
using Stilargo.Core.Interiors.Doors;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Doors.json</c>. Defaults match a new <see cref="DoorSettings"/>.</summary>
    [Serializable]
    public sealed class DoorsConfig
    {
        public const string FileName = "Doors.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool outsideDoorsStartClosed = true;
        [SerializeField] private float insideDoorsStartClosedShare = DoorSettings.DefaultInsideDoorsStartClosedShare;
        [SerializeField] private float forceLockSeconds = DoorSettings.DefaultForceLockSeconds;
        [SerializeField] private float forceLockNoiseMetres = DoorSettings.DefaultForceLockNoiseMetres;
        [SerializeField] private float doorHitPoints = DoorSettings.DefaultDoorHitPoints;
        [SerializeField] private float barricadeHitPoints = DoorSettings.DefaultBarricadeHitPoints;
        [SerializeField] private bool barricadesCanBreak;
        [SerializeField] private float mutantBashDamagePerSecond = DoorSettings.DefaultBashDamagePerSecond;
        [SerializeField] private float mutantBashReachMetres = DoorSettings.DefaultBashReachMetres;
        [SerializeField] private float bashNoiseMetres = DoorSettings.DefaultBashNoiseMetres;
        [SerializeField] private float bashNoiseIntervalSeconds = DoorSettings.DefaultBashNoiseIntervalSeconds;
        [SerializeField] private float useReachMetres = DoorSettings.DefaultUseReachMetres;
        [SerializeField] private float closeReachMetres = DoorSettings.DefaultCloseReachMetres;
        [SerializeField] private float doorNoiseMetres = DoorSettings.DefaultDoorNoiseMetres;
        [SerializeField] private float swingSeconds = DoorSettings.DefaultSwingSeconds;
        [SerializeField] private float slamSwingSeconds = DoorSettings.DefaultSlamSwingSeconds;
        [SerializeField] private float slamNoiseMetres = DoorSettings.DefaultSlamNoiseMetres;
        [SerializeField] private float mutantBashDelaySeconds = DoorSettings.DefaultBashDelaySeconds;
        [SerializeField] private float buttonRangeMetres = DoorSettings.DefaultMarkerRangeMetres;
        [SerializeField] private int planksPerBarricade = DoorSettings.DefaultPlanksPerBarricade;
        [SerializeField] private float barricadeSeconds = DoorSettings.DefaultBarricadeSeconds;
        [SerializeField] private float tearDownSeconds = DoorSettings.DefaultTearDownSeconds;
        [SerializeField] private float barricadeNoiseMetres = DoorSettings.DefaultBarricadeNoiseMetres;
        [SerializeField] private float plankChancePerChest = DoorSettings.DefaultPlankChancePerChest;
        [SerializeField] private int woodPilePlanks = DoorSettings.DefaultWoodPilePlanks;
        [SerializeField] private float entranceCloseDelaySeconds = DoorSettings.DefaultEntranceCloseDelaySeconds;
        [SerializeField] private float damagedLookBelowHealthShare = DoorSettings.DefaultDamagedLookBelowHealthShare;

        [SerializeField] private float peekRangeMetres = DoorSettings.DefaultPeekRangeMetres;
        [SerializeField] private float peekViewAngleDegrees = DoorSettings.DefaultPeekViewAngleDegrees;
        [SerializeField] private float peekMaxTurnDegrees = DoorSettings.DefaultPeekMaxTurnDegrees;
        [SerializeField] private float peekTurnDegreesPerSecond = DoorSettings.DefaultPeekTurnDegreesPerSecond;
        [SerializeField] private float peekStandOffMetres = DoorSettings.DefaultPeekStandOffMetres;
        [SerializeField] private float peekCameraHeightMetres = DoorSettings.DefaultPeekCameraHeightMetres;
        [SerializeField] private float peekCameraPitchDegrees = DoorSettings.DefaultPeekCameraPitchDegrees;
        [SerializeField] private float peekCameraMoveSeconds = DoorSettings.DefaultPeekCameraMoveSeconds;
        [SerializeField] private float peekCameraSlideMetres = DoorSettings.DefaultPeekCameraSlideMetres;
        [SerializeField] private float peekCameraMinPitchDegrees = DoorSettings.DefaultPeekCameraMinPitchDegrees;
        [SerializeField] private float peekCameraMaxPitchDegrees = DoorSettings.DefaultPeekCameraMaxPitchDegrees;
        [SerializeField] private float peekCameraTiltDegreesPerSecond = DoorSettings.DefaultPeekCameraTiltDegreesPerSecond;

        public static DoorSettings Load()
        {
            return ConfigFile.Read<DoorsConfig>(FileName).ToSettings();
        }

        public DoorSettings ToSettings()
        {
            try
            {
                return new DoorSettings()
                    .WithOutsideDoorsStart(outsideDoorsStartClosed ? DoorState.Closed : DoorState.Open)
                    .WithInsideDoorsStartClosed(insideDoorsStartClosedShare)
                    .WithStrength(doorHitPoints, barricadeHitPoints)
                    .WithLockForcing(forceLockSeconds, forceLockNoiseMetres)
                    .WithBarricadesBreaking(barricadesCanBreak)
                    .WithBashing(mutantBashDamagePerSecond, mutantBashReachMetres)
                    .WithBashNoise(bashNoiseMetres, bashNoiseIntervalSeconds)
                    .WithUse(useReachMetres, doorNoiseMetres, swingSeconds)
                    .WithCloseReach(closeReachMetres)
                    .WithSlam(slamSwingSeconds, slamNoiseMetres)
                    .WithBashDelay(mutantBashDelaySeconds)
                    .WithMarkerRange(buttonRangeMetres)
                    .WithBarricading(planksPerBarricade, barricadeSeconds, tearDownSeconds)
                    .WithBarricadeNoise(barricadeNoiseMetres)
                    .WithPlankChance(plankChancePerChest)
                    .WithWoodPile(woodPilePlanks)
                    .WithEntranceCloseDelay(entranceCloseDelaySeconds)
                    .WithDamagedLook(damagedLookBelowHealthShare)
                    .WithPeek(peekRangeMetres, peekViewAngleDegrees)
                    .WithPeekTurning(peekMaxTurnDegrees, peekTurnDegreesPerSecond)
                    .WithPeekPose(peekStandOffMetres, peekCameraHeightMetres, peekCameraPitchDegrees)
                    .WithPeekCameraMove(peekCameraMoveSeconds)
                    .WithPeekCameraSlide(peekCameraSlideMetres)
                    .WithPeekCameraTilt(peekCameraMinPitchDegrees, peekCameraMaxPitchDegrees, peekCameraTiltDegreesPerSecond);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

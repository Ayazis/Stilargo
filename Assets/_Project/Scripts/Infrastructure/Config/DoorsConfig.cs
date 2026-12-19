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
        [SerializeField] private float doorHitPoints = DoorSettings.DefaultDoorHitPoints;
        [SerializeField] private float barricadeHitPoints = DoorSettings.DefaultBarricadeHitPoints;
        [SerializeField] private float mutantBashDamagePerSecond = DoorSettings.DefaultBashDamagePerSecond;
        [SerializeField] private float mutantBashReachMetres = DoorSettings.DefaultBashReachMetres;
        [SerializeField] private float bashNoiseMetres = DoorSettings.DefaultBashNoiseMetres;
        [SerializeField] private float bashNoiseIntervalSeconds = DoorSettings.DefaultBashNoiseIntervalSeconds;
        [SerializeField] private float useReachMetres = DoorSettings.DefaultUseReachMetres;
        [SerializeField] private float doorNoiseMetres = DoorSettings.DefaultDoorNoiseMetres;
        [SerializeField] private float swingSeconds = DoorSettings.DefaultSwingSeconds;
        [SerializeField] private float buttonRangeMetres = DoorSettings.DefaultMarkerRangeMetres;
        [SerializeField] private int planksPerBarricade = DoorSettings.DefaultPlanksPerBarricade;
        [SerializeField] private float barricadeSeconds = DoorSettings.DefaultBarricadeSeconds;
        [SerializeField] private float tearDownSeconds = DoorSettings.DefaultTearDownSeconds;
        [SerializeField] private float barricadeNoiseMetres = DoorSettings.DefaultBarricadeNoiseMetres;
        [SerializeField] private float plankChancePerChest = DoorSettings.DefaultPlankChancePerChest;
        [SerializeField] private float damagedLookBelowHealthShare = DoorSettings.DefaultDamagedLookBelowHealthShare;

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
                    .WithStrength(doorHitPoints, barricadeHitPoints)
                    .WithBashing(mutantBashDamagePerSecond, mutantBashReachMetres)
                    .WithBashNoise(bashNoiseMetres, bashNoiseIntervalSeconds)
                    .WithUse(useReachMetres, doorNoiseMetres, swingSeconds)
                    .WithMarkerRange(buttonRangeMetres)
                    .WithBarricading(planksPerBarricade, barricadeSeconds, tearDownSeconds)
                    .WithBarricadeNoise(barricadeNoiseMetres)
                    .WithPlankChance(plankChancePerChest)
                    .WithDamagedLook(damagedLookBelowHealthShare);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

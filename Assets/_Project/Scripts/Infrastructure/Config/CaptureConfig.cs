using System;
using Stilargo.Core.Capture;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Capture.json</c>. Defaults match a new <see cref="CaptureSettings"/>.</summary>
    [Serializable]
    public sealed class CaptureConfig
    {
        public const string FileName = "Capture.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float searchSecondsPerRoom = CaptureSettings.DefaultSearchSecondsPerRoom;
        [SerializeField] private float speedSharePerExtraSearcher = CaptureSettings.DefaultSpeedSharePerExtraSearcher;
        [SerializeField] private int maxSearchers = CaptureSettings.DefaultMaxSearchers;
        [SerializeField] private int floorCellsPerRoom = CaptureSettings.DefaultFloorCellsPerRoom;
        [SerializeField] private float lootChancePerRoom = CaptureSettings.DefaultLootChancePerRoom;
        [SerializeField] private int lootMinMoney = CaptureSettings.DefaultLootMinMoney;
        [SerializeField] private int lootMaxMoney = CaptureSettings.DefaultLootMaxMoney;
        [SerializeField] private float streetLootCacheShare = CaptureSettings.DefaultStreetLootCacheShare;

        public static CaptureSettings Load()
        {
            return ConfigFile.Read<CaptureConfig>(FileName).ToSettings();
        }

        public CaptureSettings ToSettings()
        {
            try
            {
                return new CaptureSettings()
                    .WithSearch(searchSecondsPerRoom, speedSharePerExtraSearcher, maxSearchers)
                    .WithFloorCellsPerRoom(floorCellsPerRoom)
                    .WithLoot(lootChancePerRoom, lootMinMoney, lootMaxMoney)
                    .WithStreetLootCacheShare(streetLootCacheShare);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

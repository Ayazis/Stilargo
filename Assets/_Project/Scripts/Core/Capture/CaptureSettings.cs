using System;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// Tunable values for searching and claiming buildings, loaded from <c>Capture.json</c>. Defaults match the shipped
    /// file; every setter validates.
    /// </summary>
    public sealed class CaptureSettings
    {
        public const float DefaultSearchSecondsPerRoom = 8f;
        public const float DefaultSpeedSharePerExtraSearcher = 0.5f;
        public const int DefaultMaxSearchers = 3;
        public const int DefaultFloorCellsPerRoom = 2;
        public const float DefaultLootChancePerRoom = 0.3f;
        public const int DefaultLootMinMoney = 10;
        public const int DefaultLootMaxMoney = 40;
        public const float DefaultStreetLootCacheShare = 0.5f;

        /// <summary>Seconds one searcher needs for one room.</summary>
        public float SearchSecondsPerRoom { get; private set; } = DefaultSearchSecondsPerRoom;

        /// <summary>Extra search speed each searcher beyond the first adds, as a share of one searcher's speed.</summary>
        public float SpeedSharePerExtraSearcher { get; private set; } = DefaultSpeedSharePerExtraSearcher;

        /// <summary>Searchers beyond this many add no speed.</summary>
        public int MaxSearchers { get; private set; } = DefaultMaxSearchers;

        /// <summary>Placeholder interiors: one room per this many floor cells on every storey.</summary>
        public int FloorCellsPerRoom { get; private set; } = DefaultFloorCellsPerRoom;

        public float LootChancePerRoom { get; private set; } = DefaultLootChancePerRoom;

        public int LootMinMoney { get; private set; } = DefaultLootMinMoney;

        public int LootMaxMoney { get; private set; } = DefaultLootMaxMoney;

        /// <summary>Share of the street loot caches that are still placed, now that searches find loot too.</summary>
        public float StreetLootCacheShare { get; private set; } = DefaultStreetLootCacheShare;

        public CaptureSettings WithSearch(float secondsPerRoom, float speedSharePerExtraSearcher, int maxSearchers)
        {
            if (!(secondsPerRoom > 0f) || float.IsInfinity(secondsPerRoom))
            {
                throw new ArgumentOutOfRangeException(nameof(secondsPerRoom), secondsPerRoom, "Search seconds per room must be positive and finite.");
            }

            if (!(speedSharePerExtraSearcher >= 0f) || float.IsInfinity(speedSharePerExtraSearcher))
            {
                throw new ArgumentOutOfRangeException(nameof(speedSharePerExtraSearcher), speedSharePerExtraSearcher, "Speed share must be zero or more and finite.");
            }

            if (maxSearchers < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSearchers), maxSearchers, "At least one searcher must count.");
            }

            SearchSecondsPerRoom = secondsPerRoom;
            SpeedSharePerExtraSearcher = speedSharePerExtraSearcher;
            MaxSearchers = maxSearchers;
            return this;
        }

        public CaptureSettings WithFloorCellsPerRoom(int cells)
        {
            if (cells < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(cells), cells, "Floor cells per room must be at least 1.");
            }

            FloorCellsPerRoom = cells;
            return this;
        }

        public CaptureSettings WithLoot(float chancePerRoom, int minMoney, int maxMoney)
        {
            RequireShare(chancePerRoom, nameof(chancePerRoom));
            if (minMoney < 0 || maxMoney < minMoney)
            {
                throw new ArgumentOutOfRangeException(nameof(minMoney), minMoney, "Loot needs 0 <= min <= max.");
            }

            LootChancePerRoom = chancePerRoom;
            LootMinMoney = minMoney;
            LootMaxMoney = maxMoney;
            return this;
        }

        public CaptureSettings WithStreetLootCacheShare(float share)
        {
            RequireShare(share, nameof(share));
            StreetLootCacheShare = share;
            return this;
        }

        /// <summary>How many street caches remain out of <paramref name="configuredCount"/>, rounded to the nearest.</summary>
        public int StreetCachesOutOf(int configuredCount)
        {
            return (int)Math.Round(configuredCount * StreetLootCacheShare, MidpointRounding.AwayFromZero);
        }

        private static void RequireShare(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be in [0, 1].");
            }
        }
    }
}

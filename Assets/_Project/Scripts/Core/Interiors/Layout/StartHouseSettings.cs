using System;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// The shape of the start house's interior, loaded from <c>StartHouse.json</c>: its size on the fine layout grid,
    /// how rooms are split, and the sizes of doors, windows, stairs and furniture. Sizes are in layout cells of
    /// <see cref="CellMetres"/> each. The defaults give an 18 x 14 m house of two 3.5 m storeys.
    /// </summary>
    public sealed class StartHouseSettings
    {
        public const float DefaultCellMetres = 0.5f;
        public const float DefaultRifleChancePerRoom = 0f;
        public const float DefaultDrawerNoise = 2f;
        public const float DefaultCupboardNoise = 5f;
        public const float DefaultForcedNoise = 12f;
        public const float DefaultStoreyHeightMetres = 3.5f;
        public const int DefaultWidthCells = 36;
        public const int DefaultDepthCells = 28;
        public const int DefaultStoreys = 2;
        public const int DefaultMinRoomCells = 10;
        public const int DefaultMaxRoomCells = 20;
        public const int DefaultDoorWidthCells = 3;
        public const int DefaultWindowWidthCells = 3;
        public const int DefaultWindowSpacingCells = 4;
        public const int DefaultStairLengthCells = 10;
        public const int DefaultStairWidthCells = 4;
        public const int DefaultMinFurniturePerRoom = 2;
        public const int DefaultMaxFurniturePerRoom = 4;
        public const int DefaultMinFurnitureCells = 2;
        public const int DefaultMaxFurnitureCells = 4;
        public const int DefaultMinFurnitureDepthCells = 1;
        public const int DefaultMaxFurnitureDepthCells = 1;
        public const float DefaultDrawerOpenSeconds = 0.7f;
        public const float DefaultCupboardOpenSeconds = 1.1f;
        public const float DefaultLootShowSeconds = 2f;
        public const float DefaultUnlockSeconds = 0.35f;
        public const float DefaultHandReachSeconds = 0.3f;
        public const float DefaultTallFurnitureShare = 0.4f;
        public const int DefaultPassageCells = 3;
        public const string DefaultTemplateKey = "Detached";

        // Steeper than this and the NavMesh (agentSlope 45 in ProjectSettings) no longer lets people walk up.
        private const float MaxStairRisePerRun = 1f;

        public float CellMetres { get; private set; } = DefaultCellMetres;

        public float RifleChancePerRoom { get; private set; } = DefaultRifleChancePerRoom;

        public float DrawerNoise { get; private set; } = DefaultDrawerNoise;
        public float CupboardNoise { get; private set; } = DefaultCupboardNoise;
        public float ForcedNoise { get; private set; } = DefaultForcedNoise;

        public StartHouseSettings WithSearchNoise(float drawer, float cupboard, float forced)
        {
            Require(drawer < cupboard && cupboard < forced, "Search noise must increase from drawer to cupboard to forced lock.");
            DrawerNoise = RequirePositive(drawer, nameof(drawer));
            CupboardNoise = RequirePositive(cupboard, nameof(cupboard));
            ForcedNoise = RequirePositive(forced, nameof(forced));
            return this;
        }

        public StartHouseSettings WithRifleChance(float chance)
        {
            if (!(chance >= 0f && chance <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(chance), chance, "Rifle chance must be between zero and one.");
            }

            RifleChancePerRoom = chance;
            return this;
        }

        public float StoreyHeightMetres { get; private set; } = DefaultStoreyHeightMetres;

        public int WidthCells { get; private set; } = DefaultWidthCells;

        public int DepthCells { get; private set; } = DefaultDepthCells;

        public int Storeys { get; private set; } = DefaultStoreys;

        /// <summary>Rooms are split until no side is longer than this.</summary>
        public int MaxRoomCells { get; private set; } = DefaultMaxRoomCells;

        /// <summary>No room side is shorter than this.</summary>
        public int MinRoomCells { get; private set; } = DefaultMinRoomCells;

        public int DoorWidthCells { get; private set; } = DefaultDoorWidthCells;

        public int WindowWidthCells { get; private set; } = DefaultWindowWidthCells;

        /// <summary>Solid wall left between two windows.</summary>
        public int WindowSpacingCells { get; private set; } = DefaultWindowSpacingCells;

        public int StairLengthCells { get; private set; } = DefaultStairLengthCells;

        public int StairWidthCells { get; private set; } = DefaultStairWidthCells;

        public int MinFurniturePerRoom { get; private set; } = DefaultMinFurniturePerRoom;

        public int MaxFurniturePerRoom { get; private set; } = DefaultMaxFurniturePerRoom;

        public int MinFurnitureCells { get; private set; } = DefaultMinFurnitureCells;

        public int MaxFurnitureCells { get; private set; } = DefaultMaxFurnitureCells;

        /// <summary>How far furniture stands out from its wall; <see cref="MinFurnitureCells"/> is its length along it.</summary>
        public int MinFurnitureDepthCells { get; private set; } = DefaultMinFurnitureDepthCells;

        public int MaxFurnitureDepthCells { get; private set; } = DefaultMaxFurnitureDepthCells;

        /// <summary>How long a drawer slides; as long as its recordings.</summary>
        public float DrawerOpenSeconds { get; private set; } = DefaultDrawerOpenSeconds;

        /// <summary>How long cupboard doors swing; as long as their recordings.</summary>
        public float CupboardOpenSeconds { get; private set; } = DefaultCupboardOpenSeconds;

        /// <summary>How long found loot stays visible in the open piece before it is gone.</summary>
        public float LootShowSeconds { get; private set; } = DefaultLootShowSeconds;

        /// <summary>The pause between the key or the breaking lock and the doors moving.</summary>
        public float UnlockSeconds { get; private set; } = DefaultUnlockSeconds;

        /// <summary>From the start of a soldier's reach until the hand is on the drawer or door.</summary>
        public float HandReachSeconds { get; private set; } = DefaultHandReachSeconds;

        /// <summary>Share of furniture that is tall (blocks sight); the rest is low.</summary>
        public float TallFurnitureShare { get; private set; } = DefaultTallFurnitureShare;

        /// <summary>
        /// The narrowest free gap a character walks through: stair landings, gaps between furniture and the space in
        /// front of doors. The NavMesh agent is 0.5 m in radius, so this must stay well over a metre.
        /// </summary>
        public int PassageCells { get; private set; } = DefaultPassageCells;

        /// <summary>The <c>Interiors.json</c> template that names the rooms.</summary>
        public string TemplateKey { get; private set; } = DefaultTemplateKey;

        public float WidthMetres => WidthCells * CellMetres;

        public float DepthMetres => DepthCells * CellMetres;

        public StartHouseSettings WithGrid(float cellMetres, float storeyHeightMetres)
        {
            CellMetres = RequirePositive(cellMetres, nameof(cellMetres));
            StoreyHeightMetres = RequirePositive(storeyHeightMetres, nameof(storeyHeightMetres));
            return this;
        }

        public StartHouseSettings WithSize(int widthCells, int depthCells, int storeys)
        {
            WidthCells = RequireAtLeast(widthCells, 1, nameof(widthCells));
            DepthCells = RequireAtLeast(depthCells, 1, nameof(depthCells));
            Storeys = RequireAtLeast(storeys, 1, nameof(storeys));
            return this;
        }

        public StartHouseSettings WithRoomCells(int minCells, int maxCells)
        {
            MinRoomCells = RequireAtLeast(minCells, 1, nameof(minCells));
            // A side one cell over the maximum must still split into two sides of at least the minimum.
            MaxRoomCells = RequireAtLeast(maxCells, minCells + minCells - 1, nameof(maxCells));
            return this;
        }

        public StartHouseSettings WithOpenings(int doorWidthCells, int windowWidthCells, int windowSpacingCells)
        {
            DoorWidthCells = RequireAtLeast(doorWidthCells, 1, nameof(doorWidthCells));
            WindowWidthCells = RequireAtLeast(windowWidthCells, 1, nameof(windowWidthCells));
            WindowSpacingCells = RequireAtLeast(windowSpacingCells, 1, nameof(windowSpacingCells));
            return this;
        }

        public StartHouseSettings WithStairs(int lengthCells, int widthCells)
        {
            StairLengthCells = RequireAtLeast(lengthCells, 1, nameof(lengthCells));
            StairWidthCells = RequireAtLeast(widthCells, 1, nameof(widthCells));
            return this;
        }

        public StartHouseSettings WithPassage(int cells)
        {
            PassageCells = RequireAtLeast(cells, 1, nameof(cells));
            return this;
        }

        public StartHouseSettings WithFurnitureCount(int minPerRoom, int maxPerRoom)
        {
            MinFurniturePerRoom = RequireAtLeast(minPerRoom, 0, nameof(minPerRoom));
            MaxFurniturePerRoom = RequireAtLeast(maxPerRoom, minPerRoom, nameof(maxPerRoom));
            return this;
        }

        public StartHouseSettings WithFurnitureSize(int minCells, int maxCells, float tallShare)
        {
            MinFurnitureCells = RequireAtLeast(minCells, 1, nameof(minCells));
            MaxFurnitureCells = RequireAtLeast(maxCells, minCells, nameof(maxCells));
            if (!(tallShare >= 0f && tallShare <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(tallShare), tallShare, "Tall furniture share must be between 0 and 1.");
            }

            TallFurnitureShare = tallShare;
            return this;
        }

        public StartHouseSettings WithFurnitureDepth(int minCells, int maxCells)
        {
            MinFurnitureDepthCells = RequireAtLeast(minCells, 1, nameof(minCells));
            MaxFurnitureDepthCells = RequireAtLeast(maxCells, minCells, nameof(maxCells));
            return this;
        }

        public StartHouseSettings WithOpenSeconds(float drawer, float cupboard)
        {
            DrawerOpenSeconds = RequirePositive(drawer, nameof(drawer));
            CupboardOpenSeconds = RequirePositive(cupboard, nameof(cupboard));
            return this;
        }

        public StartHouseSettings WithLootTiming(float lootShowSeconds, float unlockSeconds)
        {
            LootShowSeconds = RequirePositive(lootShowSeconds, nameof(lootShowSeconds));
            UnlockSeconds = RequirePositive(unlockSeconds, nameof(unlockSeconds));
            return this;
        }

        public StartHouseSettings WithHandReach(float seconds)
        {
            HandReachSeconds = RequirePositive(seconds, nameof(seconds));
            return this;
        }

        public StartHouseSettings WithTemplate(string templateKey)
        {
            if (string.IsNullOrWhiteSpace(templateKey))
            {
                throw new ArgumentException("The interior template key must not be empty.", nameof(templateKey));
            }

            TemplateKey = templateKey;
            return this;
        }

        /// <summary>A copy to change into another house of the same make, leaving this one as it is.</summary>
        public StartHouseSettings Copy()
        {
            return (StartHouseSettings)MemberwiseClone();
        }

        /// <summary>
        /// Checks the values that only make sense together: rooms fit the house and their doors, stairs fit a room
        /// and are walkable. Call after all <c>With</c> methods.
        /// </summary>
        public StartHouseSettings Validated()
        {
            Require(MinRoomCells >= DoorWidthCells + 2, $"minRoomCells ({MinRoomCells}) must leave a cell either side of a {DoorWidthCells}-cell door.");
            Require(MinRoomCells >= WindowWidthCells + 2, $"minRoomCells ({MinRoomCells}) must leave a cell either side of a {WindowWidthCells}-cell window.");
            Require(WidthCells >= MinRoomCells && DepthCells >= MinRoomCells, $"The house ({WidthCells} x {DepthCells}) must be at least one room ({MinRoomCells}) each way.");
            Require(StairLengthCells + PassageCells + PassageCells <= WidthCells && StairWidthCells <= DepthCells, "The stairs plus a landing at each end must fit inside the house.");
            Require(StairWidthCells + PassageCells <= MinRoomCells, "A room must fit the stairs plus a passage beside them.");
            Require(StoreyHeightMetres / (StairLengthCells * CellMetres) <= MaxStairRisePerRun, $"Stairs of {StairLengthCells * CellMetres} m for a {StoreyHeightMetres} m storey are steeper than 45 degrees.");
            Require(MaxFurnitureCells + PassageCells <= MinRoomCells, "Furniture plus a passage must fit inside the smallest room.");
            Require(MaxFurnitureDepthCells <= MaxFurnitureCells, "Furniture must not be deeper than its longest length.");
            return this;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new ArgumentException(message);
            }
        }

        private static int RequireAtLeast(int value, int minimum, string name)
        {
            if (value < minimum)
            {
                throw new ArgumentOutOfRangeException(name, value, $"Must be at least {minimum}.");
            }

            return value;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }

            return value;
        }
    }
}

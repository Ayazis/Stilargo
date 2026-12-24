using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>StartHouse.json</c>; see <see cref="StartHouseSettings"/> and <see cref="StartHouseLook"/>.</summary>
    [Serializable]
    public sealed class StartHouseConfig
    {
        public const string FileName = "StartHouse.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float cellMetres = StartHouseSettings.DefaultCellMetres;
        [SerializeField] private float rifleChancePerRoom = StartHouseSettings.DefaultRifleChancePerRoom;
        [SerializeField] private float drawerNoiseMetres = StartHouseSettings.DefaultDrawerNoise;
        [SerializeField] private float cupboardNoiseMetres = StartHouseSettings.DefaultCupboardNoise;
        [SerializeField] private float forcedLockNoiseMetres = StartHouseSettings.DefaultForcedNoise;
        [SerializeField] private float storeyHeightMetres = StartHouseSettings.DefaultStoreyHeightMetres;
        [SerializeField] private int widthCells = StartHouseSettings.DefaultWidthCells;
        [SerializeField] private int depthCells = StartHouseSettings.DefaultDepthCells;
        [SerializeField] private int storeys = StartHouseSettings.DefaultStoreys;
        [SerializeField] private int minRoomCells = StartHouseSettings.DefaultMinRoomCells;
        [SerializeField] private int maxRoomCells = StartHouseSettings.DefaultMaxRoomCells;
        [SerializeField] private int doorWidthCells = StartHouseSettings.DefaultDoorWidthCells;
        [SerializeField] private int windowWidthCells = StartHouseSettings.DefaultWindowWidthCells;
        [SerializeField] private int windowSpacingCells = StartHouseSettings.DefaultWindowSpacingCells;
        [SerializeField] private int stairLengthCells = StartHouseSettings.DefaultStairLengthCells;
        [SerializeField] private int stairWidthCells = StartHouseSettings.DefaultStairWidthCells;
        [SerializeField] private int passageCells = StartHouseSettings.DefaultPassageCells;
        [SerializeField] private int minFurniturePerRoom = StartHouseSettings.DefaultMinFurniturePerRoom;
        [SerializeField] private int maxFurniturePerRoom = StartHouseSettings.DefaultMaxFurniturePerRoom;
        [SerializeField] private int minFurnitureCells = StartHouseSettings.DefaultMinFurnitureCells;
        [SerializeField] private int maxFurnitureCells = StartHouseSettings.DefaultMaxFurnitureCells;
        [SerializeField] private int minFurnitureDepthCells = StartHouseSettings.DefaultMinFurnitureDepthCells;
        [SerializeField] private int maxFurnitureDepthCells = StartHouseSettings.DefaultMaxFurnitureDepthCells;
        [SerializeField] private float drawerOpenSeconds = StartHouseSettings.DefaultDrawerOpenSeconds;
        [SerializeField] private float cupboardOpenSeconds = StartHouseSettings.DefaultCupboardOpenSeconds;
        [SerializeField] private float lootShowSeconds = StartHouseSettings.DefaultLootShowSeconds;
        [SerializeField] private float unlockSeconds = StartHouseSettings.DefaultUnlockSeconds;
        [SerializeField] private float handReachSeconds = StartHouseSettings.DefaultHandReachSeconds;
        [SerializeField] private float tallFurnitureShare = StartHouseSettings.DefaultTallFurnitureShare;
        [SerializeField] private string interiorTemplate = StartHouseSettings.DefaultTemplateKey;
        [SerializeField] private float wallThicknessMetres = StartHouseLook.DefaultWallThicknessMetres;
        [SerializeField] private float floorThicknessMetres = StartHouseLook.DefaultFloorThicknessMetres;
        [SerializeField] private float windowSillMetres = StartHouseLook.DefaultWindowSillMetres;
        [SerializeField] private float groundFloorWindowTopMetres = StartHouseLook.DefaultGroundWindowTopMetres;
        [SerializeField] private float upperFloorWindowTopMetres = StartHouseLook.DefaultUpperWindowTopMetres;
        [SerializeField] private float doorTopMetres = StartHouseLook.DefaultDoorTopMetres;
        [SerializeField] private float lowFurnitureMetres = StartHouseLook.DefaultLowFurnitureMetres;
        [SerializeField] private float tallFurnitureMetres = StartHouseLook.DefaultTallFurnitureMetres;
        [SerializeField] private float cutawayWallMetres = StartHouseLook.DefaultCutawayWallMetres;
        [SerializeField] private float groundMarginMetres = StartHouseLook.DefaultGroundMarginMetres;
        [SerializeField] private float treeClearanceMetres = StartHouseLook.DefaultTreeClearanceMetres;
        [SerializeField] private string wallColor = StartHouseLook.DefaultWallColor;
        [SerializeField] private string floorColor = StartHouseLook.DefaultFloorColor;
        [SerializeField] private string roofColor = StartHouseLook.DefaultRoofColor;
        [SerializeField] private string stairColor = StartHouseLook.DefaultStairColor;
        [SerializeField] private string lowFurnitureColor = StartHouseLook.DefaultLowFurnitureColor;
        [SerializeField] private string tallFurnitureColor = StartHouseLook.DefaultTallFurnitureColor;

        public static StartHouseConfig Load()
        {
            return ConfigFile.Read<StartHouseConfig>(FileName);
        }

        public StartHouseSettings ToSettings()
        {
            try
            {
                return new StartHouseSettings()
                    .WithGrid(cellMetres, storeyHeightMetres)
                    .WithRifleChance(rifleChancePerRoom)
                    .WithSearchNoise(drawerNoiseMetres, cupboardNoiseMetres, forcedLockNoiseMetres)
                    .WithSize(widthCells, depthCells, storeys)
                    .WithRoomCells(minRoomCells, maxRoomCells)
                    .WithOpenings(doorWidthCells, windowWidthCells, windowSpacingCells)
                    .WithStairs(stairLengthCells, stairWidthCells)
                    .WithPassage(passageCells)
                    .WithFurnitureCount(minFurniturePerRoom, maxFurniturePerRoom)
                    .WithFurnitureSize(minFurnitureCells, maxFurnitureCells, tallFurnitureShare)
                    .WithFurnitureDepth(minFurnitureDepthCells, maxFurnitureDepthCells)
                    .WithOpenSeconds(drawerOpenSeconds, cupboardOpenSeconds)
                    .WithLootTiming(lootShowSeconds, unlockSeconds)
                    .WithHandReach(handReachSeconds)
                    .WithTemplate(interiorTemplate)
                    .Validated();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }

        public StartHouseLook ToLook(StartHouseSettings layout)
        {
            try
            {
                return new StartHouseLook()
                    .WithThickness(wallThicknessMetres, floorThicknessMetres)
                    .WithOpenings(windowSillMetres, doorTopMetres)
                    .WithWindowTops(groundFloorWindowTopMetres, upperFloorWindowTopMetres)
                    .WithFurniture(lowFurnitureMetres, tallFurnitureMetres)
                    .WithCutaway(cutawayWallMetres, groundMarginMetres)
                    .WithTreeClearance(treeClearanceMetres)
                    .WithShellColors(HudColor.Parse(wallColor), HudColor.Parse(floorColor), HudColor.Parse(roofColor))
                    .WithFittingColors(HudColor.Parse(stairColor), HudColor.Parse(lowFurnitureColor), HudColor.Parse(tallFurnitureColor))
                    .ValidatedFor(layout);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

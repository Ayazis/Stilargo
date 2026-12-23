using System;
using System.Collections.Generic;
using Stilargo.Editor.Rendering;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The materials of the first house after a hundred years: grey boards, peeling paint, rust and dust. They are its own,
    /// so the lived-in town keeps its colours. Slot names are those in <c>docs/start-house-model-contract.md</c>.
    /// </summary>
    public static class StartHouseLooks
    {
        /// <summary>Folder under <c>World</c> the first house's materials share.</summary>
        public const string MaterialFolder = "StartHouseMaterials";

        private const string PaintTextures = "room_paint";
        private const string PlasterTextures = "worn_plaster_wall";
        private const string ClayTextures = "weathered_grime";
        private const string StoneTextures = "rock_pitted_mossy";
        private const string BoardTextures = "grey_boards";
        private const string RustTextures = "rusty_metal_04";
        private const string EnamelTextures = "PaintedMetal012";
        private const string TileTextures = "Tiles133D";
        private const string SoilTextures = "farm_soil";
        private const string ScanPrefix = "Scan";
        private const string BakedSuffix = "Baked";
        private const float PaintMetresPerTile = 3f;
        private const float ClayMetresPerTile = 0.5f;
        private const float StoneMetresPerTile = 1.2f;
        private const float BoardMetresPerTile = 1.5f;
        private const float MetalMetresPerTile = 1f;

        private static readonly IReadOnlyDictionary<string, HouseMaterialLook> Plants = BakedBuildingLooks.ForRuin("House1Ruin");

        private static readonly Dictionary<string, HouseMaterialLook> Own = new Dictionary<string, HouseMaterialLook>
        {
            // Projected in world space, so paint and brick run on from one wall model to the next.
            { "RoomPaintFront", HouseMaterialLook.Scanned(Color.white, PaintTextures, PaintMetresPerTile) },
            { "RoomPaintBack", HouseMaterialLook.Scanned(Color.white, PaintTextures, PaintMetresPerTile) },

            // Every brick is modelled, so its surface is plain dirty clay: a brick scan would draw a second set of joints.
            { "OldBrick", HouseMaterialLook.Scanned(new Color(0.5f, 0.42f, 0.38f), ClayTextures, ClayMetresPerTile).Worn() },
            { "OldBrickDark", HouseMaterialLook.Scanned(new Color(0.34f, 0.3f, 0.3f), ClayTextures, ClayMetresPerTile).Worn() },
            { "OldBrickPale", HouseMaterialLook.Scanned(new Color(0.57f, 0.53f, 0.51f), ClayTextures, ClayMetresPerTile).Worn() },
            { "PlasterEdge", HouseMaterialLook.Scanned(new Color(0.68f, 0.69f, 0.7f), "plastered_wall", 1.5f) },
            { "WallCut", HouseMaterialLook.Weathered(new Color(0.2f, 0.18f, 0.16f), 0.08f) },
            { "Brick", HouseMaterialLook.Scanned(new Color(0.62f, 0.64f, 0.66f), "red_brick", 1.4f).Worn() },
            { "BrickBroken", HouseMaterialLook.Scanned(new Color(0.62f, 0.63f, 0.63f), "brick_4", 1.05f).Worn() },
            { "Mortar", HouseMaterialLook.Plastered(new Color(0.42f, 0.4f, 0.37f), 0.1f) },
            // The scan is brown; the tint takes it to a dark, dirty grey.
            { "Stone", HouseMaterialLook.Scanned(new Color(0.46f, 0.53f, 0.6f), StoneTextures, StoneMetresPerTile).Worn() },
            { "StoneDark", HouseMaterialLook.Scanned(new Color(0.37f, 0.43f, 0.49f), StoneTextures, StoneMetresPerTile).Worn() },
            { "RotWood", HouseMaterialLook.ScannedMetric(new Color(0.72f, 0.7f, 0.67f), BoardTextures, BoardMetresPerTile) },
            { "RustedIron", HouseMaterialLook.Weathered(new Color(0.32f, 0.21f, 0.15f), 0.22f) },
            { "InsideSoot", HouseMaterialLook.Painted(new Color(0.12f, 0.1f, 0.09f), 0.1f) },
            { "MossClump", CanalTownModelAssets.Looks["Moss"] },
            { "RoofTile", HouseMaterialLook.Weathered(new Color(0.46f, 0.3f, 0.22f), 0.25f) },
            { "RoofTileChannel", HouseMaterialLook.Weathered(new Color(0.37f, 0.24f, 0.17f), 0.2f) },

            // Through the models' UVs in metres, so grain follows each board and moving parts keep their surface.
            { "GreyBoards", HouseMaterialLook.ScannedMetric(Color.white, BoardTextures, BoardMetresPerTile) },
            { "GreyBoardsDark", HouseMaterialLook.ScannedMetric(new Color(0.81f, 0.81f, 0.8f), BoardTextures, BoardMetresPerTile) },
            { "GreyWood", HouseMaterialLook.ScannedMetric(new Color(0.93f, 0.92f, 0.9f), BoardTextures, BoardMetresPerTile) },
            { "GreyWoodDark", HouseMaterialLook.ScannedMetric(new Color(0.7f, 0.69f, 0.68f), BoardTextures, BoardMetresPerTile) },
            { "RustedMetal", HouseMaterialLook.ScannedMetric(Color.white, RustTextures, MetalMetresPerTile) },
            { "CastIron", HouseMaterialLook.ScannedMetric(new Color(0.68f, 0.66f, 0.66f), RustTextures, MetalMetresPerTile) },
            { "ChippedEnamel", HouseMaterialLook.ScannedMetric(new Color(0.8f, 0.8f, 0.77f), EnamelTextures, MetalMetresPerTile) },
            { "KitchenTile", HouseMaterialLook.ScannedMetric(new Color(0.85f, 0.81f, 0.74f), TileTextures, MetalMetresPerTile) },
            { "GardenSoil", HouseMaterialLook.Scanned(new Color(0.72f, 0.84f, 1f), SoilTextures, 2f) },
            { "LitterPlaster", HouseMaterialLook.Scanned(new Color(0.8f, 0.79f, 0.76f), PlasterTextures, PaintMetresPerTile) },
            { "LitterLeaf", HouseMaterialLook.LeafCards(new Color(0.85f, 0.84f, 0.82f), "ivy_cards") },
            { "FadedPlastic", HouseMaterialLook.Weathered(new Color(0.36f, 0.34f, 0.31f), 0.3f) },
            { "DarkGlass", HouseMaterialLook.Painted(new Color(0.03f, 0.03f, 0.035f), 0.7f) },
            { "Ceramic", HouseMaterialLook.Weathered(new Color(0.76f, 0.75f, 0.71f), 0.5f) },
        };

        /// <summary>The look of a slot: the first house's own, else a wild plant's, else the town's.</summary>
        public static HouseMaterialLook For(string slot)
        {
            // Scanned and baked models have a sheet of their own, a texture set named after its slot.
            if (slot.StartsWith(ScanPrefix, StringComparison.Ordinal) || slot.EndsWith(BakedSuffix, StringComparison.Ordinal))
            {
                return HouseMaterialLook.Baked(slot);
            }

            if (Own.TryGetValue(slot, out HouseMaterialLook look) || Plants.TryGetValue(slot, out look)
                || CanalTownModelAssets.Looks.TryGetValue(slot, out look))
            {
                return look;
            }

            throw new InvalidOperationException($"No look for material slot '{slot}'. Add it to {nameof(StartHouseLooks)}.");
        }

        /// <summary>Imports a model with these materials for the slots it has.</summary>
        public static GameObject Import(string modelPath, string script)
        {
            return ModelSlots.Import(modelPath, script, MaterialFolder, For);
        }
    }
}

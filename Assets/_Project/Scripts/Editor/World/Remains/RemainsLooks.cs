using System;
using System.Collections.Generic;
using Stilargo.Editor.Rendering;
using UnityEngine;

namespace Stilargo.Editor.World.Remains
{
    /// <summary>
    /// The materials of the town's remains: rusted paint, corrugated iron, perished rubber and rotten cloth, and the muted
    /// growth and earth on them. Every other slot looks as it does in the first house (<see cref="StartHouseLooks"/>). Metal
    /// and cloth map through the models' UVs in metres, so rust and weave keep their size on every prop.
    /// </summary>
    internal static class RemainsLooks
    {
        private const string FlakingPaintTextures = "PaintedMetal011";
        private const string RustTextures = "rusty_metal_04";
        private const string ClothTextures = "hessian_230";
        private const string ConcreteTextures = "plastered_wall";
        private const string MossTextures = "moss_wood";
        private const string GrassTextures = "Grass004";
        private const string SoilTextures = "farm_soil";
        private const float MetalMetresPerTile = 1f;
        private const float ClothMetresPerTile = 0.5f;
        private const float ConcreteMetresPerTile = 1.5f;
        private const float MossMetresPerTile = 0.8f;
        private const float GrassMetresPerTile = 1.6f;
        private const float SoilMetresPerTile = 1.4f;

        // Barely toned down: the scans reflect about a tenth of the light, and the town is lit by lamps and the moon.
        private static readonly Color PlantTint = new Color(0.96f, 0.98f, 0.9f);

        private static readonly Dictionary<string, HouseMaterialLook> Own = new Dictionary<string, HouseMaterialLook>
        {
            // White paint under heavy rust, so a tint colours the paint and hardly the rust.
            { "RustedPaint", HouseMaterialLook.ScannedMetric(new Color(0.62f, 0.6f, 0.56f), FlakingPaintTextures, MetalMetresPerTile) },
            { "RustedPaintRed", HouseMaterialLook.ScannedMetric(new Color(0.42f, 0.25f, 0.22f), FlakingPaintTextures, MetalMetresPerTile) },
            { "RustedPaintGreen", HouseMaterialLook.ScannedMetric(new Color(0.42f, 0.48f, 0.4f), FlakingPaintTextures, MetalMetresPerTile) },
            { "RustedPaintBlue", HouseMaterialLook.ScannedMetric(new Color(0.42f, 0.49f, 0.54f), FlakingPaintTextures, MetalMetresPerTile) },
            { "RustedPaintYellow", HouseMaterialLook.ScannedMetric(new Color(0.6f, 0.52f, 0.36f), FlakingPaintTextures, MetalMetresPerTile) },
            { "CorrugatedIron", HouseMaterialLook.ScannedMetric(new Color(0.86f, 0.84f, 0.82f), RustTextures, MetalMetresPerTile) },
            { "PerishedRubber", HouseMaterialLook.Weathered(new Color(0.09f, 0.088f, 0.085f), 0.18f) },
            { "Burlap", HouseMaterialLook.ScannedMetric(new Color(0.46f, 0.46f, 0.44f), ClothTextures, ClothMetresPerTile) },
            { "RottenCanvas", HouseMaterialLook.ScannedMetric(new Color(0.42f, 0.45f, 0.36f), ClothTextures, ClothMetresPerTile) },
            // Growth and earth lie in patches side by side, so their colours stay close together; the lived-in town's lime
            // moss and orange pots stand out against its grey streets.
            { "Moss", HouseMaterialLook.Scanned(new Color(0.6f, 0.56f, 0.7f), MossTextures, MossMetresPerTile) },
            { "Grass", HouseMaterialLook.Scanned(new Color(0.62f, 0.6f, 0.66f), GrassTextures, GrassMetresPerTile) },
            { "Soil", HouseMaterialLook.Scanned(new Color(0.66f, 0.78f, 0.95f), SoilTextures, SoilMetresPerTile) },
            { "Foliage", HouseMaterialLook.Painted(new Color(0.13f, 0.18f, 0.08f), 0.2f) },
            { "Leaf", HouseMaterialLook.Painted(new Color(0.1f, 0.15f, 0.06f), 0.25f) },
            { "Olive", HouseMaterialLook.Painted(new Color(0.19f, 0.2f, 0.1f), 0.2f) },
            { "Reed", HouseMaterialLook.Painted(new Color(0.26f, 0.26f, 0.15f), 0.15f) },
            { "Straw", HouseMaterialLook.Weathered(new Color(0.4f, 0.35f, 0.24f), 0.1f) },
            { "Terracotta", HouseMaterialLook.Weathered(new Color(0.4f, 0.28f, 0.21f), 0.12f) },
            { "RoofTileA", HouseMaterialLook.Weathered(new Color(0.4f, 0.26f, 0.19f), 0.15f) },
            { "RoofTileB", HouseMaterialLook.Weathered(new Color(0.43f, 0.29f, 0.21f), 0.15f) },
            { "RoofTileC", HouseMaterialLook.Weathered(new Color(0.36f, 0.23f, 0.17f), 0.15f) },
            { "TileDark", HouseMaterialLook.Weathered(new Color(0.3f, 0.19f, 0.14f), 0.12f) },
            { "TileLichen", HouseMaterialLook.Weathered(new Color(0.38f, 0.32f, 0.24f), 0.1f) },
            { "Shutter", HouseMaterialLook.Weathered(new Color(0.27f, 0.31f, 0.25f), 0.12f) },
            { "ShutterFaded", HouseMaterialLook.Weathered(new Color(0.36f, 0.38f, 0.32f), 0.1f) },

            // Straw in the sheet turns to yellow in the game's light.
            { "PlantGrowth", HouseMaterialLook.FlutteringLeafCards(new Color(0.78f, 0.76f, 0.7f), "PlantGrowth") },
            { "OldConcrete", HouseMaterialLook.Scanned(new Color(0.52f, 0.52f, 0.5f), ConcreteTextures, ConcreteMetresPerTile).Worn() },
        };

        /// <summary>Folder under <c>World</c> the remains and the town's worn props share.</summary>
        public const string MaterialFolder = "RemainsMaterials";

        public static HouseMaterialLook For(string slot)
        {
            if (Own.TryGetValue(slot, out HouseMaterialLook look))
            {
                return look;
            }

            // A plant's leaves are cut out of a sheet of its own, a texture set named after its slot.
            return slot.StartsWith(WildPlants.RemainsPlantPrefix, StringComparison.Ordinal) ? HouseMaterialLook.FlutteringLeafCards(PlantTint, slot) : StartHouseLooks.For(slot);
        }
    }
}

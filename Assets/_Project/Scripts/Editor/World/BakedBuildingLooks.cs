using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The material looks every building baked by the Blender kit (<c>Tools/Art/kit</c>) uses, so a new building needs
    /// no looks of its own: its baked sheets, plus the slots the bake leaves out (<c>kit.build.bake_specs</c>).
    /// </summary>
    public static class BakedBuildingLooks
    {
        /// <summary>Suffix of the house sheet: everything but the slots below, baked into one texture set.</summary>
        public const string HouseSheetSuffix = "Baked";

        /// <summary>Suffix of the roof sheet: the modelled roof tiles, baked into a set of their own.</summary>
        public const string RoofSheetSuffix = "RoofBaked";

        // The roof deck shows only in the gaps between the modelled tiles: dark, dusty, matte.
        private static readonly Color RoofDeckColour = new Color(0.12f, 0.06f, 0.04f);
        private const float RoofDeckSmoothness = 0.15f;

        // Poly Haven CC0 scans for the window-box plants.
        private const string PlantTextures = "periwinkle_plant";
        private const string RedPlantTextures = "periwinkle_plant_red";

        // Glass lets this much of the curtains and dark room behind it through; the rest is its own tint and reflection.
        private const float GlassOpacity = 0.45f;
        private static readonly Color GlassTint = new Color(0.04f, 0.05f, 0.06f);
        private const float GlassSmoothness = 0.92f;

        // A row house's side walls, hidden by its neighbours, are plain render left out of the bake.
        private static readonly Color PartyWallColour = new Color(1f, 0.95f, 0.85f);
        private const float PartyWallSmoothness = 0.1f;

        private static readonly Color LampGlowColour = new Color(0.9f, 0.7f, 0.4f);
        private const float LampGlowSmoothness = 0.8f;

        /// <summary>The looks for <paramref name="model"/>, keyed by the FBX's material slot names.</summary>
        public static IReadOnlyDictionary<string, HouseMaterialLook> For(string model)
        {
            if (string.IsNullOrWhiteSpace(model))
            {
                throw new ArgumentException("A baked building needs its model name: the sheets are named after it.", nameof(model));
            }

            string houseSheet = model + HouseSheetSuffix;
            string roofSheet = model + RoofSheetSuffix;
            return new Dictionary<string, HouseMaterialLook>
            {
                { houseSheet, HouseMaterialLook.Baked(houseSheet) },
                { roofSheet, HouseMaterialLook.Baked(roofSheet) },
                { "Glass", HouseMaterialLook.Glazed(GlassTint, GlassSmoothness, GlassOpacity) },
                { "LampGlow", HouseMaterialLook.Painted(LampGlowColour, LampGlowSmoothness) },
                { "PlantPink", HouseMaterialLook.ScannedFoliage(PlantTextures) },
                { "PlantRed", HouseMaterialLook.ScannedFoliage(RedPlantTextures) },
                { "RoofUnder", HouseMaterialLook.Painted(RoofDeckColour, RoofDeckSmoothness) },
                { "PartyWall", HouseMaterialLook.Plastered(PartyWallColour, PartyWallSmoothness) },
            };
        }
    }
}

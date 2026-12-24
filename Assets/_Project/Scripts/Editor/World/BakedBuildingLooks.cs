using System;
using System.Collections.Generic;
using Stilargo.Editor.Rendering;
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

        /// <summary>Suffix of a ruin's inside sheet: its rooms' plaster, brick, floors and timbers.</summary>
        public const string InsideSheetSuffix = "InsideBaked";

        // A ruin's weeds (Tools/Art/kit/weeds.py) are cards cut from the blade and frond atlases of two Poly Haven
        // scans (CC0). The grass atlas is pale, half dry blades: tinted as kit.weeds.TINTS tints it, the ferns a little
        // duller, next to the ruin's dark ivy.
        private const string GrassTextures = "grass_medium_02";
        private const string FernTextures = "fern_02";
        private const string BrambleTextures = "bramble_cards";
        private static readonly Color GrassTint = new Color(0.42f, 0.55f, 0.3f);
        private static readonly Color FernTint = new Color(0.8f, 0.85f, 0.8f);

        // Its ivy (Tools/Art/kit/ivy.py): sprig cards from the atlas make_ivy_cards.py renders, on old woody stems
        // under the town trees' scanned bark, darkened as ivy wood is.
        private const string IvyTextures = "ivy_cards";
        private const string IvyStemTextures = "bark_platanus";
        private const float IvyStemMetresPerTile = 0.6f;
        private static readonly Color IvyStemTint = new Color(0.6f, 0.55f, 0.5f);

        // Its leaf mass (Tools/Art/kit/ivy_mass.py): a lumpy shell under the cards, tiled with the shingled leaves
        // make_ivy_mass_texture.py renders on one 1.2 m tile, with parallax so the leaves keep their depth up close. The
        // shell's UVs already count tiles (kit/ivy_mass.py, TILE_METRES), so one UV unit is one tile.
        private const string IvyMassTextures = "ivy_mass";
        private const float IvyMassUvUnitsPerTile = 1f;
        private const float IvyMassParallaxCentimetres = 3f;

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
                { houseSheet, HouseMaterialLook.Baked(houseSheet).Wearing(SurfaceWear.Foot) },
                { roofSheet, HouseMaterialLook.Baked(roofSheet) },
                { "Glass", HouseMaterialLook.Glazed(GlassTint, GlassSmoothness, GlassOpacity).Wearing(SurfaceWear.Window) },
                { "LampGlow", HouseMaterialLook.Painted(LampGlowColour, LampGlowSmoothness).Wearing(SurfaceWear.Lamp) },
                { "PlantPink", HouseMaterialLook.ScannedFoliage(PlantTextures) },
                { "PlantRed", HouseMaterialLook.ScannedFoliage(RedPlantTextures) },
                { "RoofUnder", HouseMaterialLook.Painted(RoofDeckColour, RoofDeckSmoothness) },
                { "PartyWall", HouseMaterialLook.Plastered(PartyWallColour, PartyWallSmoothness).Wearing(SurfaceWear.Foot) },
            };
        }

        /// <summary>
        /// The looks for a ruin (<c>Tools/Art/build_house_1_ruin.py</c>): a baked building's, plus the inside sheet of
        /// its open rooms, its weeds and ivy, alpha-cut cards, the ivy's stems and its opaque leaf mass.
        /// </summary>
        public static IReadOnlyDictionary<string, HouseMaterialLook> ForRuin(string model)
        {
            var looks = new Dictionary<string, HouseMaterialLook>();
            foreach (KeyValuePair<string, HouseMaterialLook> look in For(model))
            {
                looks.Add(look.Key, look.Value);
            }

            string insideSheet = model + InsideSheetSuffix;
            looks.Add(insideSheet, HouseMaterialLook.Baked(insideSheet));
            looks.Add(WildPlants.GrassSlot, HouseMaterialLook.LeafCards(GrassTint, GrassTextures));
            looks.Add(WildPlants.FernSlot, HouseMaterialLook.LeafCards(FernTint, FernTextures));
            looks.Add(WildPlants.BrambleSlot, HouseMaterialLook.LeafCards(Color.white, BrambleTextures));
            looks.Add(WildPlants.IvyLeafSlot, HouseMaterialLook.LeafCards(Color.white, IvyTextures));
            looks.Add(WildPlants.IvyStemSlot, HouseMaterialLook.Scanned(IvyStemTint, IvyStemTextures, IvyStemMetresPerTile));
            looks.Add(WildPlants.IvyMassSlot, HouseMaterialLook.ScannedRelief(Color.white, IvyMassTextures, IvyMassUvUnitsPerTile, IvyMassParallaxCentimetres));
            return looks;
        }
    }
}

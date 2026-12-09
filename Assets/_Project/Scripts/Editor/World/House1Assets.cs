using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The Blender-built House 1 (<c>Tools/Art/build_house_1.py</c>, from <c>ConceptArt/CanalTown/House_1.png</c>) as a
    /// prefab, with each of the script's material slots remapped to an HDRP material.
    /// </summary>
    public static class House1Assets
    {
        // Everything but the parts below is baked into one texture sheet by Tools/Art/build_house_1.py (option A of
        // docs/aaa-assets-plan.md); the scans, tints and wear that make it up are set in that script.
        private const string BakedTextures = "House1Baked";

        // Poly Haven CC0 scans for the parts that keep their own material.
        private const string RoofTextures = "clay_roof_tiles_02";
        private const float RoofMetresPerTile = 2.5f;
        private const float RoofTileDepthCentimetres = 4f;
        private const string PlantTextures = "periwinkle_plant";
        private const string RedPlantTextures = "periwinkle_plant_red";

        // Glass lets this much of the curtains and dark room behind it through; the rest is its own tint and reflection.
        private const float GlassOpacity = 0.45f;

        private static readonly Dictionary<string, HouseMaterialLook> Looks = new Dictionary<string, HouseMaterialLook>
        {
            { BakedTextures, HouseMaterialLook.Baked(BakedTextures) },
            { "Glass", HouseMaterialLook.Glazed(new Color(0.04f, 0.05f, 0.06f), 0.92f, GlassOpacity) },
            { "LampGlow", HouseMaterialLook.Painted(new Color(0.9f, 0.7f, 0.4f), 0.8f) },
            { "PlantPink", HouseMaterialLook.ScannedFoliage(PlantTextures) },
            { "PlantRed", HouseMaterialLook.ScannedFoliage(RedPlantTextures) },
            { "RoofTiles", HouseMaterialLook.ScannedRelief(new Color(1f, 0.95f, 0.9f), RoofTextures, RoofMetresPerTile, RoofTileDepthCentimetres) },
        };

        public static GameObject LoadOrCreatePrefab()
        {
            return new BlenderHouseAssets("House1", "Tools/Art/build_house_1.py", Looks).LoadOrCreatePrefab();
        }

        /// <summary>
        /// Re-applies House 1's materials and prefab after the model or its looks change, without regenerating the
        /// shared <c>World.prefab</c> (batch: <c>-executeMethod Stilargo.Editor.World.House1Assets.Rebuild</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild House 1")]
        public static void Rebuild()
        {
            LoadOrCreatePrefab();
            AssetDatabase.SaveAssets();
        }
    }
}

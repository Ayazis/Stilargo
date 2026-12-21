using System;
using System.Collections.Generic;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    public static class StartHouseShellAssets
    {
        private const string Folder = "StartHouse";
        private const string ModelFolder = "Assets/_Project/Art/Models/" + Folder;
        private const string Script = "Tools/Art/build_start_house_shell.py";
        private const string Field = "_startHouseShell.";

        private static readonly IReadOnlyDictionary<string, HouseMaterialLook> Plants = BakedBuildingLooks.ForRuin("House1Ruin");
        private static readonly Dictionary<string, HouseMaterialLook> Looks = new Dictionary<string, HouseMaterialLook>
        {
            { "Brick", HouseMaterialLook.Scanned(new Color(0.55f, 0.62f, 0.68f), "red_brick", 1.4f).Worn() },
            { "BrickBroken", HouseMaterialLook.Scanned(new Color(0.57f, 0.61f, 0.62f), "brick_4", 1.05f).Worn() },
            { "InsidePaint0", HouseMaterialLook.Scanned(new Color(0.57f, 0.59f, 0.59f), "painted_plaster_wall", 4f).Worn() },
            { "Mortar", HouseMaterialLook.Plastered(new Color(0.35f, 0.32f, 0.28f), 0.1f) },
            { "Stone", HouseMaterialLook.Scanned(new Color(0.84f, 0.8f, 0.74f), "beige_wall_001", 2f).Worn() },
            { "RotWood", HouseMaterialLook.Scanned(new Color(0.68f, 0.61f, 0.53f), "weathered_brown_planks", 2f).Worn() },
            { "RustedIron", HouseMaterialLook.Weathered(new Color(0.32f, 0.21f, 0.15f), 0.22f) },
            { "InsideSoot", HouseMaterialLook.Painted(new Color(0.12f, 0.1f, 0.09f), 0.1f) },
            { "MossClump", CanalTownModelAssets.Looks["Moss"] },
            { "RoofTile", HouseMaterialLook.Weathered(new Color(0.49f, 0.28f, 0.19f), 0.25f) },
            { "RoofTileChannel", HouseMaterialLook.Weathered(new Color(0.4f, 0.22f, 0.14f), 0.2f) },
        };

        public static void AssignTo(CitySpawner spawner)
        {
            string[] masonry = { "Brick", "BrickBroken", "InsidePaint0", "Mortar" };
            string[] dressedStone = { "Mortar", "Stone", "StoneDark" };
            Assign("_groundWindow", "GroundWindow", "Brick", "Mortar", "RotWood", "Stone", "StoneDark");
            Assign("_upperWindow", "UpperWindow", "Brick", "BrickBroken", "Mortar", "RotWood", "Stone", "StoneDark");
            Assign("_balcony", "Balcony", "RustedIron", "Stone");
            Assign("_roof", "StartHouseRoof", "Brick", "BrickBroken", "InsideSoot", "MossClump", "RoofTile",
                "RoofTileC", "RoofTileChannel", "RoofUnder", "RotWood", "Stone");
            Assign("_groundPanels._pier", "GroundPier", masonry);
            Assign("_groundPanels._spall", "GroundSpall", masonry);
            Assign("_groundPanels._sill", "GroundSill", masonry);
            Assign("_groundPanels._shortHeader", "GroundLintel", masonry);
            Assign("_groundPanels._tallHeader", "GroundDoorLintel", masonry);
            Assign("_upperPanels._pier", "Pier", masonry);
            Assign("_upperPanels._fracture", "Fracture", masonry);
            Assign("_upperPanels._spall", "Spall", masonry);
            Assign("_upperPanels._breach", "Breach", masonry);
            Assign("_upperPanels._sill", "Sill", masonry);
            Assign("_upperPanels._tallHeader", "Lintel", masonry);
            Assign("_stringCourse", "StringCourse", dressedStone);
            Assign("_plinth", "Plinth", dressedStone);
            Assign("_wornBoards", "WornBoards", "RotWood", "Wood");
            Assign("_cut", "Cut", masonry);
            Assign("_boards", "Floorboards", "RotWood", "Wood");
            Assign("_stairs", "Stairs", "RotWood", "Wood");
            Assign("_ivy", "Ivy", WildPlants.IvyLeafSlot);
            Assign("_rubble", "Rubble", "BrickBroken", "Mortar", "RotWood", "StoneGrime", "Wood",
                WildPlants.GrassSlot, WildPlants.FernSlot);

            void Assign(string field, string model, params string[] slots)
            {
                var looks = new Dictionary<string, HouseMaterialLook>();
                foreach (string slot in slots)
                {
                    if (!Looks.TryGetValue(slot, out HouseMaterialLook look) && !Plants.TryGetValue(slot, out look))
                    {
                        look = CanalTownModelAssets.Looks[slot];
                    }

                    looks.Add(slot, look);
                }

                SerializedFields.Assign(spawner, Field + field, Import(model, looks));
            }
        }

        [MenuItem("Stilargo/Rebuild Start House Shell")]
        public static void Rebuild()
        {
            GameObject world = PrefabUtility.LoadPrefabContents(WorldPrefabBuilder.PrefabPath);
            try
            {
                CitySpawner spawner = world.GetComponentInChildren<CitySpawner>(true);
                if (spawner == null)
                {
                    throw new InvalidOperationException($"{WorldPrefabBuilder.PrefabPath} has no {nameof(CitySpawner)}.");
                }

                AssignTo(spawner);
                PrefabUtility.SaveAsPrefabAsset(world, WorldPrefabBuilder.PrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(world);
            }
        }

        private static GameObject Import(string name, IReadOnlyDictionary<string, HouseMaterialLook> looks)
        {
            string path = $"{ModelFolder}/{name}.fbx";
            new BlenderHouseAssets(Folder, Script, looks).FromModel(path).ImportMaterials();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
    }
}
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// Puts the wear shaders on the town's existing materials: damp wall feet, mossy quays, puddles, lit windows and lamp
    /// glass. Changes materials only, no models or prefabs. A full rebuild of the models ends with the same materials.
    /// Batch: <c>-executeMethod Stilargo.Editor.World.SurfaceWearAssets.Rebuild</c>.
    /// </summary>
    public static class SurfaceWearAssets
    {
        // The showcase house is built by its own scripts but uses the same looks.
        private static readonly string[] ShowcaseHouses = { "House1", "House1Ruin" };

        [MenuItem("Stilargo/Rebuild Surface Wear")]
        public static void Rebuild()
        {
            int refreshed = new BlenderHouseAssets(CanalTownModelAssets.MaterialFolder, null, CanalTownModelAssets.Looks).RefreshWear();
            var buildings = new List<string>(CanalTownModelAssets.KitBakedModels);
            buildings.AddRange(ShowcaseHouses);
            foreach (string building in buildings)
            {
                refreshed += new BlenderHouseAssets(building, null, BakedBuildingLooks.For(building)).RefreshWear();
            }

            CityLookAssets.RefreshGroundWear();
            AssetDatabase.SaveAssets();
            Debug.Log($"Surface wear on {refreshed} materials and the ground.");
        }
    }
}

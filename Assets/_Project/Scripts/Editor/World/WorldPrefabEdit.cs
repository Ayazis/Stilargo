using System;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>Changes the city spawner in the World prefab without rebuilding the rest of the town.</summary>
    internal static class WorldPrefabEdit
    {
        public static void Apply(Action<CitySpawner> change)
        {
            GameObject world = PrefabUtility.LoadPrefabContents(WorldPrefabBuilder.PrefabPath);
            try
            {
                CitySpawner spawner = world.GetComponentInChildren<CitySpawner>(true);
                if (spawner == null)
                {
                    throw new InvalidOperationException($"{WorldPrefabBuilder.PrefabPath} has no {nameof(CitySpawner)}.");
                }

                change(spawner);
                PrefabUtility.SaveAsPrefabAsset(world, WorldPrefabBuilder.PrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(world);
            }
        }
    }
}

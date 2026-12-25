using System.IO;
using Stilargo.Editor.World;
using Stilargo.Editor.World.Remains;
using Stilargo.Gameplay.Animation;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Makes the prefabs of what soldiers hold, from the models of <c>Tools/Art/build_held_items.py</c>, and puts the rifle in
    /// every soldier's hands. They share the sheets of the same things lying about the town
    /// (batch: <c>-executeMethod Stilargo.Editor.Units.HeldItemAssets.Build</c>).
    /// </summary>
    public static class HeldItemAssets
    {
        internal const string ModelScript = "Tools/Art/build_held_items.py";
        private const string ModelFolder = "Assets/_Project/Art/Models/Held";
        private const string PrefabFolder = "Assets/_Project/Units/Resources/" + HeldItems.ResourceFolder;

        // The FBX comes in with the barrel or blade along -Z; turned round, it points forward.
        private static readonly Quaternion Forward = Quaternion.Euler(0f, 180f, 0f);

        [MenuItem("Stilargo/Build Held Items")]
        public static void Build()
        {
            foreach (string item in new[] { HeldItems.Pistol, HeldItems.Knife, HeldItems.Bandage })
            {
                SavePrefab(item);
            }

            RifleAssets.ArmAvatars();
            AssetDatabase.SaveAssets();
            Debug.Log("Built the held items.");
        }

        /// <summary>Imports a held model with the materials it shares with the remains.</summary>
        internal static GameObject Import(string item)
        {
            return ModelSlots.Import($"{ModelFolder}/{item}.fbx", ModelScript, RemainsLooks.MaterialFolder, RemainsLooks.For);
        }

        /// <summary>Stands a held model below <paramref name="root"/>, pointing forward.</summary>
        internal static GameObject Stand(string item, Transform root)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Import(item), root);
            model.transform.localRotation = Forward;
            return model;
        }

        private static void SavePrefab(string item)
        {
            Directory.CreateDirectory(PrefabFolder);
            var root = new GameObject(item);
            try
            {
                Stand(item, root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{item}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}

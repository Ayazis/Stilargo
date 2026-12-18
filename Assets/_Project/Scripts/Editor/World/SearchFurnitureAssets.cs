using System;
using System.Linq;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Editor.Rendering;
using Stilargo.Editor.Units;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Interiors;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The start house's searchable furniture and loot (<c>Tools/Art/build_search_furniture.py</c>) as prefabs, with
    /// the canal kit's materials, and assigned to the city spawner.
    /// </summary>
    public static class SearchFurnitureAssets
    {
        private const string Script = "Tools/Art/build_search_furniture.py";
        private const string ModelFolder = "Assets/_Project/Art/Models/SearchFurniture";
        private const string Folder = "SearchFurniture";
        private const string PrefabFolder = "Assets/_Project/World/" + Folder;
        private const string FloorTextures = "worn_planks";
        private const float FloorMetresPerTile = 2f;
        private const string PackName = "SearchPack";
        private const string Field = "_furnitureModels.";

        private static readonly (string Name, FurnitureHeight Height, int LengthCells)[] Pieces =
        {
            ("LowChest_W2", FurnitureHeight.Low, 2),
            ("LowChest_W3", FurnitureHeight.Low, 3),
            ("LowChest_W4", FurnitureHeight.Low, 4),
            ("TallCupboard_W2", FurnitureHeight.Tall, 2),
            ("TallCupboard_W3", FurnitureHeight.Tall, 3),
            ("TallCupboard_W4", FurnitureHeight.Tall, 4),
        };

        public static void AssignTo(CitySpawner spawner)
        {
            if (spawner == null)
            {
                throw new ArgumentNullException(nameof(spawner));
            }

            var serialized = new SerializedObject(spawner);
            SerializedProperty entries = serialized.FindProperty(Field + "_pieces");
            entries.arraySize = Pieces.Length;
            for (int index = 0; index < Pieces.Length; index++)
            {
                (string name, FurnitureHeight height, int lengthCells) = Pieces[index];
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("_height").enumValueIndex = (int)height;
                entry.FindPropertyRelative("_lengthCells").intValue = lengthCells;
                entry.FindPropertyRelative("_prefab").objectReferenceValue = FurniturePrefab(name);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            SerializedFields.Assign(spawner, Field + "_pack", SavePrefab(PackName, root => { }));
            SerializedFields.Assign(spawner, Field + "_key", SavePrefab("SearchKey", CastNoShadows));
            SerializedFields.Assign(spawner, Field + "_cash", SavePrefab("CashTray", CastNoShadows));
            SerializedFields.Assign(spawner, Field + "_rifle", RifleAssets.LoadOrCreateRifle());
            SerializedFields.Assign(spawner, Field + "_floor", FloorMaterial());
        }

        private static GameObject FurniturePrefab(string name)
        {
            return SavePrefab(name, root =>
            {
                var rig = root.AddComponent<FurnitureRig>();
                Assign(rig, "_standSocket", Require(root, "Socket_Stand"));
                Assign(rig, "_lootSocket", Require(root, "Socket_Loot"));
                Assign(rig, "_rifleSocket", Find(root, "Socket_Rifle"));
                Assign(rig, "_drawer", Find(root, "Drawer_Open"));
                Assign(rig, "_leftDoor", Find(root, "Door_Left"));
                Assign(rig, "_rightDoor", Find(root, "Door_Right"));
                AssignObject(rig, "_closedLock", Find(root, "Lock_Closed"));
                AssignObject(rig, "_brokenLock", Find(root, "Lock_Broken"));
            });
        }

        // Small loot casts no shadows: they cost draws and can't be seen from the camera.
        private static void CastNoShadows(GameObject root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static GameObject SavePrefab(string name, Action<GameObject> dress)
        {
            string modelPath = $"{ModelFolder}/{name}.fbx";
            new BlenderHouseAssets(Folder, Script, CanalTownModelAssets.Looks, CanalTownModelAssets.MaterialFolder)
                .FromModel(modelPath)
                .ImportMaterials();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
            {
                throw new InvalidOperationException($"No model at {modelPath}. Run {Script} in Blender.");
            }

            var root = new GameObject(name);
            try
            {
                PrefabUtility.InstantiatePrefab(model, root.transform);
                dress(root);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Material FloorMaterial()
        {
            string path = $"{PrefabFolder}/StartHouseFloor.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = HdrpMaterials.CreateLit(Color.white);
                AssetDatabase.CreateAsset(material, path);
            }

            HdrpMaterials.ApplyTriplanarTextures(material, SurfaceTextures.Load(FloorTextures), FloorMetresPerTile);
            EditorUtility.SetDirty(material);
            return material;
        }

        // Blender numbers repeated names across files, so a suffix such as ".001" still matches.
        private static Transform Find(GameObject root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(part => part.name == name || part.name.StartsWith(name + ".", StringComparison.Ordinal));
        }

        private static Transform Require(GameObject root, string name)
        {
            Transform part = Find(root, name);
            if (part == null)
            {
                throw new InvalidOperationException($"{root.name} has no '{name}'. Check {Script}.");
            }

            return part;
        }

        private static void AssignObject(FurnitureRig rig, string field, Transform part)
        {
            Assign(rig, field, part == null ? null : (UnityEngine.Object)part.gameObject);
        }

        private static void Assign(FurnitureRig rig, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(rig);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

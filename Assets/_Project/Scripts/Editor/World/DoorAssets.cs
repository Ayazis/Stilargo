using System;
using System.Linq;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Interiors;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The start house's doors (<c>Tools/Art/build_doors.py</c>) as prefabs with a <see cref="DoorRig"/> and the
    /// canal kit's materials, assigned to the city spawner. See <c>docs/door-art-plan.md</c> for the rig contract.
    /// </summary>
    public static class DoorAssets
    {
        private const string Script = "Tools/Art/build_doors.py";
        private const string ModelFolder = "Assets/_Project/Art/Models/Doors";
        private const string Folder = "Doors";
        private const string PrefabFolder = "Assets/_Project/World/" + Folder;
        private const string Field = "_doorModels._doors";
        private const string BoardPrefix = "Board_";
        private const string HardwareSlot = "DoorIron";

        private static readonly (string Name, DoorwaySide Side, int WidthCells)[] Doors =
        {
            ("DoorInside_W3", DoorwaySide.Inside, 3),
            ("DoorOutside_W3", DoorwaySide.Outside, 3),
        };

        public static void AssignTo(CitySpawner spawner)
        {
            if (spawner == null)
            {
                throw new ArgumentNullException(nameof(spawner));
            }

            EnsureFolder();
            var serialized = new SerializedObject(spawner);
            SerializedProperty entries = serialized.FindProperty(Field);
            entries.arraySize = Doors.Length;
            for (int index = 0; index < Doors.Length; index++)
            {
                (string name, DoorwaySide side, int widthCells) = Doors[index];
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("_side").enumValueIndex = (int)side;
                entry.FindPropertyRelative("_widthCells").intValue = widthCells;
                entry.FindPropertyRelative("_prefab").objectReferenceValue = DoorPrefab(name);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Rebuilds the door prefabs and assigns them in the existing <c>World.prefab</c>, without regenerating it
        /// (batch: <c>-executeMethod Stilargo.Editor.World.DoorAssets.Rebuild</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Start House Doors")]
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
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(world);
            }

            AssetDatabase.SaveAssets();
        }

        private static GameObject DoorPrefab(string name)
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
                Dress(root);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void Dress(GameObject root)
        {
            var rig = root.AddComponent<DoorRig>();
            var serialized = new SerializedObject(rig);
            serialized.FindProperty("_insideSocket").objectReferenceValue = Require(root, "Socket_Inside");
            serialized.FindProperty("_hingeA").objectReferenceValue = Require(root, "Hinge_A");
            serialized.FindProperty("_hingeB").objectReferenceValue = Require(root, "Hinge_B");
            serialized.FindProperty("_leafA").objectReferenceValue = Require(root, "Leaf_A").gameObject;
            serialized.FindProperty("_leafB").objectReferenceValue = Require(root, "Leaf_B").gameObject;
            serialized.FindProperty("_damagedLeafA").objectReferenceValue = ObjectOf(Find(root, "Leaf_A_Damaged"));
            serialized.FindProperty("_damagedLeafB").objectReferenceValue = ObjectOf(Find(root, "Leaf_B_Damaged"));
            serialized.FindProperty("_broken").objectReferenceValue = ObjectOf(Find(root, "Broken"));
            Transform[] boards = root.GetComponentsInChildren<Transform>(true)
                .Where(part => part.name.StartsWith(BoardPrefix, StringComparison.Ordinal))
                .OrderBy(part => part.name, StringComparer.Ordinal)
                .ToArray();
            SerializedProperty boardList = serialized.FindProperty("_boards");
            boardList.arraySize = boards.Length;
            for (int index = 0; index < boards.Length; index++)
            {
                boardList.GetArrayElementAtIndex(index).objectReferenceValue = boards[index].gameObject;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            RemoveColliders(root);
            HardwareCastsNoShadows(root);
        }

        // The NavMesh obstacle closes the doorway; colliders would only catch clicks meant for the floor.
        private static void RemoveColliders(GameObject root)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                UnityEngine.Object.DestroyImmediate(collider, true);
            }
        }

        private static void HardwareCastsNoShadows(GameObject root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterials.All(material => material != null && material.name.Contains(HardwareSlot)))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/World", Folder);
            }
        }

        private static UnityEngine.Object ObjectOf(Transform part)
        {
            return part == null ? null : part.gameObject;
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
    }
}

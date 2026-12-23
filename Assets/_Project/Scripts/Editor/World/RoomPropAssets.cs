using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// The props, litter and stains that dress the first house's rooms as prefabs, assigned to the city spawner. Each
    /// prefab's name is the prop's id in <c>RoomDressing.json</c>.
    /// </summary>
    public static class RoomPropAssets
    {
        private const string PropFolder = "Assets/_Project/Art/Models/RoomProps";
        private const string PropScript = "Tools/Art/build_room_props.py";
        private const string LitterFolder = "Assets/_Project/Art/Models/StartHouseGround";
        private const string LitterScript = "Tools/Art/build_start_house_ground.py";
        internal const string StainFolder = WorldFolder + "/" + PrefabFolder;
        private const string WorldFolder = "Assets/_Project/World";
        private const string PrefabFolder = "RoomProps";
        private const string Field = "_roomProps.";
        private const string LoosePlanks = "LoosePlanks";
        private const string Toolbox = "Toolbox";

        private static readonly string[] Props =
        {
            "Television", "Armchair", "Stove", "KitchenCounter", "Cooker", "Fridge", "TableSet", "ChairFallen", "BedSingle", "BedDouble",
            "BedsideTable", "Radiator",
        };

        private static readonly string[] Litter =
        {
            "LitterPlasterA", "LitterPlasterB", "LitterBrickA", "LitterBrickB", "LitterLeavesA", "LitterLeavesB", "LitterLeavesC", "LitterLeavesCorner",
        };

        // Iron that has stood in damp for a century leaves rust on the boards under it.
        private static readonly Dictionary<string, Vector2> RustUnder = new Dictionary<string, Vector2>
        {
            { "Stove", new Vector2(1.1f, 1f) },
            { "Radiator", new Vector2(1.4f, 0.6f) },
            { "Cooker", new Vector2(0.9f, 1f) },
            { "Fridge", new Vector2(1f, 1f) },
        };

        public static void AssignTo(CitySpawner spawner)
        {
            if (spawner == null)
            {
                throw new ArgumentNullException(nameof(spawner));
            }

            var stains = new RoomStains(StainFolder);
            List<(string Id, GameObject Prefab)> entries = Props.Select(name => (name, PropPrefab(name, stains)))
                .Concat(Litter.Select(name => (name, Prefab(name, root => Stand(root, LitterFolder, name, LitterScript)))))
                .Concat(RoomStains.Ids.Select(id => (id, Prefab(id, root => stains.Lay(root, id)))))
                .ToList();
            var serialized = new SerializedObject(spawner);
            SerializedProperty list = serialized.FindProperty(Field + "_props");
            list.arraySize = entries.Count;
            for (int index = 0; index < entries.Count; index++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("_id").stringValue = entries[index].Id;
                entry.FindPropertyRelative("_prefab").objectReferenceValue = entries[index].Prefab;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            SerializedFields.Assign(spawner, Field + "_loosePlanks", PropPrefab(LoosePlanks, stains));
            SerializedFields.Assign(spawner, Field + "_toolbox", PropPrefab(Toolbox, stains));
        }

        /// <summary>Rebuilds everything the first house is made of: shell, furniture, props and their materials.</summary>
        [MenuItem("Stilargo/Rebuild First House")]
        public static void RebuildFirstHouse()
        {
            WorldPrefabEdit.Apply(spawner =>
            {
                StartHouseShellAssets.AssignTo(spawner);
                SearchFurnitureAssets.AssignTo(spawner);
                AssignTo(spawner);
            });
        }

        [MenuItem("Stilargo/Rebuild Room Props")]
        public static void Rebuild()
        {
            WorldPrefabEdit.Apply(AssignTo);
        }

        private static GameObject PropPrefab(string name, RoomStains stains)
        {
            return Prefab(name, root =>
            {
                Stand(root, PropFolder, name, PropScript);
                if (RustUnder.TryGetValue(name, out Vector2 size))
                {
                    stains.LayRust(root, size);
                }
            });
        }

        private static void Stand(GameObject root, string folder, string name, string script)
        {
            PrefabUtility.InstantiatePrefab(StartHouseLooks.Import($"{folder}/{name}.fbx", script), root.transform);
        }

        internal static GameObject Prefab(string name, Action<GameObject> fill)
        {
            EnsureFolder();
            var root = new GameObject(name);
            try
            {
                fill(root);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{StainFolder}/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(StainFolder))
            {
                AssetDatabase.CreateFolder(WorldFolder, PrefabFolder);
            }
        }
    }
}

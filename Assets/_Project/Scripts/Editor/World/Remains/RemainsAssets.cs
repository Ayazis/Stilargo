using System.Collections.Generic;
using System.IO;
using System.Linq;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.City.Remains;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World.Remains
{
    /// <summary>
    /// Turns every model in <c>Art/Models/Remains</c> (built by <c>Tools/Art/build_remains_*.py</c>) into a prefab, and
    /// lists them in the <see cref="RemainsCatalogue"/>. A new model only needs its FBX in a folder there and its name in
    /// <c>Remains.json</c> or <c>RoomDressing.json</c>. Leaves the shared <c>World.prefab</c> alone
    /// (batch: <c>-executeMethod Stilargo.Editor.World.Remains.RemainsAssets.Rebuild</c>).
    /// </summary>
    public static class RemainsAssets
    {
        private const string ModelFolder = "Assets/_Project/Art/Models/Remains";
        private const string ModelScripts = "Tools/Art/build_remains_*.py";
        private const string WorldFolder = "Assets/_Project/World";
        private const string PrefabFolder = WorldFolder + "/Remains";
        private const string ResourceFolder = PrefabFolder + "/Resources";
        private const string LoadedFolder = ResourceFolder + "/" + RemainsModel.ResourceFolder;

        // Of the screen's height: about 9 pixels at 1080p.
        private const float SmallestScreenShare = 0.008f;

        [MenuItem("Stilargo/Rebuild Remains")]
        public static void Rebuild()
        {
            BuildWith(BuildPrefab);
        }

        /// <summary>
        /// The quick way after rebuilding a few models: takes over only those whose FBX is newer than their prefab. After a
        /// change of the looks, or a pull (file times say nothing then), use <see cref="Rebuild"/>
        /// (batch: <c>-executeMethod Stilargo.Editor.World.Remains.RemainsAssets.RebuildChanged</c>).
        /// </summary>
        [MenuItem("Stilargo/Rebuild Changed Remains")]
        public static void RebuildChanged()
        {
            BuildWith(path => IsUpToDate(path) ? AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPathOf(path)) : BuildPrefab(path));
        }

        /// <summary>
        /// Gives the plants their colour from <see cref="RemainsLooks"/> and their wind again without touching a model, which takes seconds
        /// (batch: <c>-executeMethod Stilargo.Editor.World.Remains.RemainsAssets.RefreshPlantColours</c>).
        /// </summary>
        [MenuItem("Stilargo/Refresh Plant Colours")]
        public static void RefreshPlantColours()
        {
            foreach (string path in AssetDatabase.FindAssets($"{WildPlants.RemainsPlantPrefix} t:Material", new[] { $"{WorldFolder}/{RemainsLooks.MaterialFolder}" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material.name.StartsWith(WildPlants.RemainsPlantPrefix, System.StringComparison.Ordinal))
                {
                    HdrpMaterials.MakeStill(material);
                    HdrpMaterials.SetLitColor(material, RemainsLooks.For(material.name).Color);
                    HdrpMaterials.MakeFluttering(material);
                    EditorUtility.SetDirty(material);
                }
            }

            AssetDatabase.SaveAssets();
        }

        private static void BuildWith(System.Func<string, GameObject> prefabOf)
        {
            EnsureFolder(WorldFolder, "Remains");
            EnsureFolder(PrefabFolder, "Resources");
            EnsureFolder(ResourceFolder, RemainsModel.ResourceFolder);
            List<GameObject> prefabs = ModelPaths().Select(prefabOf).OrderBy(prefab => prefab.name, System.StringComparer.Ordinal).ToList();
            RemoveOthers(prefabs);
            SaveCatalogue(prefabs.Select(prefab => new RemainsModel(prefab.name, BoundsOf(prefab))));
            AssetDatabase.SaveAssets();
            foreach (GameObject prefab in prefabs)
            {
                Vector3 size = BoundsOf(prefab).size;
                Debug.Log(System.FormattableString.Invariant($"Remains {prefab.name}: {size.x:0.00} x {size.y:0.00} x {size.z:0.00} m, {TrianglesOf(prefab)} triangles"));
            }

            Debug.Log($"Built {prefabs.Count} remains.");
        }

        private static IEnumerable<string> ModelPaths()
        {
            return AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }).Select(AssetDatabase.GUIDToAssetPath);
        }

        private static string PrefabPathOf(string modelPath)
        {
            return $"{LoadedFolder}/{Path.GetFileNameWithoutExtension(modelPath)}.prefab";
        }

        private static bool IsUpToDate(string modelPath)
        {
            string prefabPath = PrefabPathOf(modelPath);
            return File.Exists(prefabPath) && File.GetLastWriteTimeUtc(prefabPath) > File.GetLastWriteTimeUtc(modelPath);
        }

        private static GameObject BuildPrefab(string modelPath)
        {
            GameObject model = ModelSlots.Import(modelPath, ModelScripts, RemainsLooks.MaterialFolder, RemainsLooks.For);
            string prefabPath = PrefabPathOf(modelPath);
            var root = new GameObject(Path.GetFileNameWithoutExtension(modelPath));
            try
            {
                PrefabUtility.InstantiatePrefab(model, root.transform);
                HideWhenTiny(root);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                // An unchanged prefab is not written again; without a new time it would count as changed forever.
                File.SetLastWriteTimeUtc(prefabPath, System.DateTime.UtcNow);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // Hundreds of props lie about; those that are only specks on the screen need not be drawn.
        private static void HideWhenTiny(GameObject root)
        {
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(SmallestScreenShare, root.GetComponentsInChildren<Renderer>()) });
            group.RecalculateBounds();
        }

        // Everything in a Resources folder is built into the exe, so the prefabs of dropped models must go.
        private static void RemoveOthers(IEnumerable<GameObject> prefabs)
        {
            var kept = new HashSet<string>(prefabs.Select(AssetDatabase.GetAssetPath));
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }).Select(AssetDatabase.GUIDToAssetPath).Where(path => !kept.Contains(path)))
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static void SaveCatalogue(IEnumerable<RemainsModel> models)
        {
            string path = $"{ResourceFolder}/{RemainsCatalogue.ResourceName}.asset";
            var catalogue = AssetDatabase.LoadAssetAtPath<RemainsCatalogue>(path);
            if (catalogue == null)
            {
                catalogue = ScriptableObject.CreateInstance<RemainsCatalogue>();
                AssetDatabase.CreateAsset(catalogue, path);
            }

            catalogue.Fill(models);
            EditorUtility.SetDirty(catalogue);
        }

        // Prefabs stand at the origin without rotation, so their renderers' world bounds are in the model's own space.
        private static Bounds BoundsOf(GameObject prefab)
        {
            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                throw new System.InvalidOperationException($"Remains model {prefab.name} has nothing to show.");
            }

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static long TrianglesOf(GameObject prefab)
        {
            return prefab.GetComponentsInChildren<MeshFilter>()
                .Sum(filter => Enumerable.Range(0, filter.sharedMesh.subMeshCount).Sum(part => (long)filter.sharedMesh.GetIndexCount(part)) / 3);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}

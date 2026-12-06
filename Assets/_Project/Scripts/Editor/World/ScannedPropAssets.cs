using System.Collections.Generic;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// Street props built from scanned Poly Haven CC0 models (<c>Tools/Art/fetch_cc0_models.py</c>) instead of the
    /// Blender kit: each prop kind is one or more copies of a scan, arranged as a small group and stood on the ground.
    /// </summary>
    public static class ScannedPropAssets
    {
        private const string ModelRoot = "Assets/_Project/Art/Models/Scanned";
        private const string PrefabRoot = "Assets/_Project/World/Scanned";

        /// <summary>
        /// Each prop: the scan, its height in metres (scans are scaled to it, whatever units their file uses) and where
        /// each copy sits, in multiples of the scaled scan's size, with its turn about the vertical.
        /// </summary>
        private static readonly Dictionary<PropKind, ScannedProp> Props = new Dictionary<PropKind, ScannedProp>
        {
            {
                PropKind.CrateStack, new ScannedProp("wooden_crate_01", 0.6f,
                    new Placement(new Vector3(-0.52f, 0f, 0f), 4f),
                    new Placement(new Vector3(0.55f, 0f, 0.08f), -7f),
                    new Placement(new Vector3(-0.45f, 1f, 0.03f), 12f))
            },
            {
                PropKind.BarrelGroup, new ScannedProp("wine_barrel_01", 0.95f,
                    new Placement(new Vector3(-0.55f, 0f, 0f), 0f),
                    new Placement(new Vector3(0.55f, 0f, 0.15f), 40f))
            },
            { PropKind.StreetPlanter, new ScannedProp("planter_box_01", 0.6f, new Placement(Vector3.zero, 0f)) },
            { PropKind.ParkBench, new ScannedProp("painted_wooden_bench", 0.85f, new Placement(Vector3.zero, 0f)) },
            {
                PropKind.Planter, new ScannedProp("planter_pot_clay", 0.55f,
                    new Placement(new Vector3(-0.6f, 0f, 0f), 0f),
                    new Placement(new Vector3(0.6f, 0f, 0.1f), 70f),
                    new Placement(new Vector3(0f, 0f, 0.9f), 150f))
            },
            { PropKind.RockA, new ScannedProp("rock_09", 0.9f, new Placement(Vector3.zero, 0f)) },
            { PropKind.RockB, new ScannedProp("namaqualand_boulder_02", 1.3f, new Placement(Vector3.zero, 0f)) },
        };

        /// <summary>The scanned prefab for <paramref name="kind"/>, or false when that kind is still kit-built.</summary>
        public static bool TryPrefab(PropKind kind, out GameObject prefab)
        {
            prefab = null;
            if (!Props.TryGetValue(kind, out ScannedProp prop))
            {
                return false;
            }

            prefab = Build(kind.ToString(), prop);
            return true;
        }

        private static GameObject Build(string name, ScannedProp prop)
        {
            string scan = prop.Scan;
            string folder = $"{ModelRoot}/{scan}";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{scan}.fbx");
            if (model == null)
            {
                throw new System.InvalidOperationException($"Scanned model {folder}/{scan}.fbx is missing. Run Tools/Art/fetch_cc0_models.py {scan}.");
            }

            Material material = LoadOrCreateMaterial(folder, scan);
            var root = new GameObject(name);
            try
            {
                Bounds size = MeasureBounds(model);
                float scale = prop.HeightMetres / size.size.y;
                foreach (Placement copy in prop.Copies)
                {
                    AddCopy(root.transform, model, material, new ScaledScan(size, scale), copy);
                }

                EnsureFolder();
                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AddCopy(Transform parent, GameObject model, Material material, ScaledScan scan, Placement copy)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            Bounds size = scan.Bounds;
            Vector3 offset = Vector3.Scale(copy.Offset, size.size) * scan.Scale;
            Vector3 standOnGround = new Vector3(-size.center.x, -size.min.y, -size.center.z) * scan.Scale;
            instance.transform.localScale = instance.transform.localScale * scan.Scale;
            instance.transform.localRotation = Quaternion.Euler(0f, copy.TurnDegrees, 0f);
            instance.transform.localPosition = offset + (instance.transform.localRotation * standOnGround);
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
            }
        }

        private static Bounds MeasureBounds(GameObject model)
        {
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                Renderer[] renderers = probe.GetComponentsInChildren<Renderer>();
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                }

                return bounds;
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        private static Material LoadOrCreateMaterial(string folder, string scan)
        {
            string path = $"{folder}/{scan}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = HdrpMaterials.CreateLit(Color.white);
                AssetDatabase.CreateAsset(material, path);
            }

            HdrpMaterials.ApplyUvTextures(material, SurfaceTextures.LoadPng(folder, scan));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(PrefabRoot))
            {
                AssetDatabase.CreateFolder("Assets/_Project/World", "Scanned");
            }
        }

        private sealed class ScannedProp
        {
            public ScannedProp(string scan, float heightMetres, params Placement[] copies)
            {
                Scan = scan;
                HeightMetres = heightMetres;
                Copies = copies;
            }

            public string Scan { get; }

            public float HeightMetres { get; }

            public Placement[] Copies { get; }
        }

        private readonly struct ScaledScan
        {
            public ScaledScan(Bounds bounds, float scale)
            {
                Bounds = bounds;
                Scale = scale;
            }

            public Bounds Bounds { get; }

            public float Scale { get; }
        }

        private readonly struct Placement
        {
            public Placement(Vector3 offset, float turnDegrees)
            {
                Offset = offset;
                TurnDegrees = turnDegrees;
            }

            public Vector3 Offset { get; }

            public float TurnDegrees { get; }
        }
    }
}

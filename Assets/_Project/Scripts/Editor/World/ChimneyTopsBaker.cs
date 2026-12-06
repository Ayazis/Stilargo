using System;
using System.IO;
using System.Linq;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// Bakes a Blender-built prefab's chimney pot tops (the <c>&lt;name&gt;.chimneys.json</c> beside its FBX) into a
    /// <see cref="ChimneyTops"/>. Models without the file (hand-built ones) are left alone.
    /// </summary>
    public static class ChimneyTopsBaker
    {
        private const string ModelRoot = "Assets/_Project/Art/Models";

        // A pot top lies on the pot's rim; anything further from the mesh means the axis conversion is wrong.
        private const float MaxDistanceFromMeshMetres = 0.3f;

        public static GameObject BakeInto(GameObject prefab)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            string jsonPath = $"{ModelRoot}/{prefab.name}/{prefab.name}.chimneys.json";
            if (!File.Exists(jsonPath))
            {
                return prefab;
            }

            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Vector3[] blender = JsonUtility.FromJson<ChimneyFile>(File.ReadAllText(jsonPath)).Points();
                Vector3[] tops = OnMesh(root, blender);
                ChimneyTops chimneys = root.GetComponent<ChimneyTops>();
                if (chimneys == null)
                {
                    chimneys = root.AddComponent<ChimneyTops>();
                }

                chimneys.Bake(tops);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // Blender is Z-up and Unity Y-up; which of X and the horizontal depth axis get mirrored on the way depends on
        // the FBX exporter's axis options and the importer, so each mirroring is tried against the mesh itself.
        private static readonly Vector3[] Mirrorings =
        {
            new Vector3(-1f, 1f, 1f), new Vector3(-1f, 1f, -1f), new Vector3(1f, 1f, 1f), new Vector3(1f, 1f, -1f),
        };

        private static Vector3[] OnMesh(GameObject root, Vector3[] blender)
        {
            Vector3[] vertices = root.GetComponentsInChildren<MeshFilter>()
                .SelectMany(filter => filter.sharedMesh.vertices.Select(vertex => root.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex))))
                .ToArray();
            foreach (Vector3 mirroring in Mirrorings)
            {
                Vector3[] tops = blender.Select(point => Vector3.Scale(new Vector3(point.x, point.z, point.y), mirroring)).ToArray();
                if (tops.All(top => vertices.Min(vertex => Vector3.Distance(vertex, top)) <= MaxDistanceFromMeshMetres))
                {
                    return tops;
                }
            }

            throw new InvalidOperationException($"No axis mapping puts the chimney tops of '{root.name}' on its mesh; check its .chimneys.json.");
        }

        [Serializable]
        private sealed class ChimneyFile
        {
            public float[] topsBlender = Array.Empty<float>();

            public Vector3[] Points()
            {
                return Enumerable.Range(0, topsBlender.Length / 3)
                    .Select(index => new Vector3(topsBlender[index * 3], topsBlender[(index * 3) + 1], topsBlender[(index * 3) + 2]))
                    .ToArray();
            }
        }
    }
}

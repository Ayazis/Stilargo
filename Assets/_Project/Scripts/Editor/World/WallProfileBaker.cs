using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City.Growth;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>
    /// Looks at a building prefab from its four sides and records in a <see cref="WallProfile"/> what each small square
    /// is: wall, opening or nothing. Openings are known by their material slots.
    /// </summary>
    public static class WallProfileBaker
    {
        private const float CellMetres = 0.25f;

        // A roof or a yard wall further back than this from the outermost wall is not the wall a climber grows on.
        private const float DeepestWallMetres = 1.2f;

        // Glass and shutters lie this much behind or before the wall and still count as what one sees there.
        private const float OpeningToleranceMetres = 0.05f;

        // Eaves and sills stick out; climbers need the wall below them.
        private const float LeastFacing = 0.7f;
        private static readonly float[] SideYaws = { 0f, 90f, 180f, 270f };
        private static readonly string[] OpeningSlots = { "Glass", "Shutter", "Door", "Frame", "Curtain", "LitWindow" };

        /// <summary>Bakes the profile into the prefab asset and returns the prefab.</summary>
        public static GameObject BakeInto(GameObject prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab)));
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                WallProfile profile = root.GetComponent<WallProfile>();
                profile = profile != null ? profile : root.AddComponent<WallProfile>();
                List<Triangle> triangles = TrianglesOf(root).ToList();
                profile.Bake(CellMetres, SideYaws.Select(yaw => Look(triangles, yaw)));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // Turned so that x runs along the wall, y towards the onlooker and z up, the way RoofRaster looks down.
        private static WallProfile.Side Look(List<Triangle> triangles, float yaw)
        {
            Quaternion toSide = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f));
            Vector3 Seen(Vector3 point)
            {
                Vector3 turned = toSide * point;
                return new Vector3(turned.x, turned.z, turned.y);
            }

            List<(Vector3 A, Vector3 B, Vector3 C, bool IsOpening)> seen = triangles
                .Where(triangle => (toSide * triangle.Normal).z > LeastFacing)
                .Select(triangle => (Seen(triangle.A), Seen(triangle.B), Seen(triangle.C), triangle.IsOpening)).ToList();
            if (seen.Count == 0)
            {
                return new WallProfile.Side(yaw, (1, 0f), new[] { WallCell.None }, new[] { 0f });
            }

            float west = seen.Min(triangle => Mathf.Min(triangle.A.x, triangle.B.x, triangle.C.x));
            float east = seen.Max(triangle => Mathf.Max(triangle.A.x, triangle.B.x, triangle.C.x));
            float top = seen.Max(triangle => Mathf.Max(triangle.A.z, triangle.B.z, triangle.C.z));
            int columns = Mathf.Max(1, Mathf.CeilToInt((east - west) / CellMetres));
            int rows = Mathf.Max(1, Mathf.CeilToInt(top / CellMetres));
            var all = new RoofRaster(west, 0f, CellMetres, columns, rows);
            var openings = new RoofRaster(west, 0f, CellMetres, columns, rows);
            foreach ((Vector3 a, Vector3 b, Vector3 c, bool isOpening) in seen)
            {
                all.Raise(a, b, c);
                if (isOpening)
                {
                    openings.Raise(a, b, c);
                }
            }

            float outermost = OutermostWall(all.Heights);
            var cells = new WallCell[columns * rows];
            var reach = new float[cells.Length];
            for (int index = 0; index < cells.Length; index++)
            {
                float front = all.Heights[index];
                bool isWall = !float.IsNaN(front) && front >= outermost - DeepestWallMetres;
                bool isOpening = isWall && !float.IsNaN(openings.Heights[index]) && openings.Heights[index] >= front - OpeningToleranceMetres;
                cells[index] = isOpening ? WallCell.Opening : isWall ? WallCell.Wall : WallCell.None;
                reach[index] = isWall ? front : 0f;
            }

            return new WallProfile.Side(yaw, (columns, west), cells, reach);
        }

        // Not the furthest point, which is a balcony or a lamp, but the plane most of the wall lies in or behind.
        private static float OutermostWall(IEnumerable<float> reaches)
        {
            const float WallShare = 0.8f;
            List<float> sorted = reaches.Where(reach => !float.IsNaN(reach)).OrderBy(reach => reach).ToList();
            return sorted.Count == 0 ? 0f : sorted[(int)((sorted.Count - 1) * WallShare)];
        }

        private static IEnumerable<Triangle> TrianglesOf(GameObject root)
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                Vector3[] corners = mesh.vertices.Select(vertex => root.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex))).ToArray();
                Material[] materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    string slot = submesh < materials.Length && materials[submesh] != null ? materials[submesh].name : string.Empty;
                    bool isOpening = OpeningSlots.Any(opening => slot.StartsWith(opening, StringComparison.Ordinal));
                    int[] indices = mesh.GetTriangles(submesh);
                    for (int index = 0; index < indices.Length; index += 3)
                    {
                        yield return new Triangle(corners[indices[index]], corners[indices[index + 1]], corners[indices[index + 2]], isOpening);
                    }
                }
            }
        }

        private readonly struct Triangle
        {
            public Triangle(Vector3 a, Vector3 b, Vector3 c, bool isOpening)
            {
                A = a;
                B = b;
                C = c;
                IsOpening = isOpening;
            }

            public Vector3 A { get; }

            public Vector3 B { get; }

            public Vector3 C { get; }

            public bool IsOpening { get; }

            public Vector3 Normal => Vector3.Cross(B - A, C - A).normalized;
        }
    }
}

using System;
using Stilargo.Core.City;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// A ring of rolling hills around the town, past the map edge, so the view from a low camera ends in land
    /// instead of an empty horizon. One mesh: a flat inner rim rising to a seeded ridge and falling away behind it.
    /// </summary>
    public static class DistantHills
    {
        private const int RingsAcross = 4;
        private const float Half = 0.5f;
        private const float RidgeShare = 0.55f;
        private const float BehindRidgeHeightShare = 0.6f;

        public static GameObject Create(Transform parent, Rect map, SkylineSettings settings, Material material, int seed)
        {
            if (settings == null || material == null)
            {
                throw new ArgumentNullException(settings == null ? nameof(settings) : nameof(material));
            }

            var hills = new GameObject("Distant Hills");
            hills.transform.SetParent(parent, false);
            hills.AddComponent<MeshFilter>().sharedMesh = BuildMesh(map, settings, new SkylineProfile(settings.MaxHeightMetres, seed));
            MeshRenderer renderer = hills.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return hills;
        }

        private static Mesh BuildMesh(Rect map, SkylineSettings settings, SkylineProfile profile)
        {
            int segments = settings.Segments;
            Vector2 centre = map.center;
            float innerRadius = (Mathf.Max(map.width, map.height) * Half * Mathf.Sqrt(2f)) + settings.GapMetres;
            float[] radialShares = { 0f, RidgeShare * Half, RidgeShare, 1f };
            float[] heightShares = { 0f, Half, 1f, BehindRidgeHeightShare };
            var vertices = new Vector3[(segments + 1) * RingsAcross];
            var uvs = new Vector2[vertices.Length];
            for (int s = 0; s <= segments; s++)
            {
                float turn = (float)s / segments;
                float angle = turn * Mathf.PI * 2f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float ridge = profile.HeightAt(turn);
                for (int r = 0; r < RingsAcross; r++)
                {
                    float radius = innerRadius + (radialShares[r] * settings.DepthMetres);
                    Vector2 flat = centre + (direction * radius);
                    int index = (s * RingsAcross) + r;
                    vertices[index] = new Vector3(flat.x, ridge * heightShares[r], flat.y);
                    uvs[index] = flat;
                }
            }

            var triangles = new int[segments * (RingsAcross - 1) * 6];
            int t = 0;
            for (int s = 0; s < segments; s++)
            {
                for (int r = 0; r < RingsAcross - 1; r++)
                {
                    int a = (s * RingsAcross) + r;
                    int b = a + RingsAcross;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                }
            }

            var mesh = new Mesh { name = "Distant Hills", vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

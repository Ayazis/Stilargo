using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>A spun glass profile and an irregular stone. Both reuse the weapon's HDRP material.</summary>
    internal static class LureMesh
    {
        private const int BottleSides = 16;
        private const int StoneSides = 7;
        private const float Millimetre = 0.001f;
        private static readonly Color Glass = new Color(0.13f, 0.43f, 0.28f);
        private static readonly Color Label = new Color(0.84f, 0.72f, 0.47f);
        private static readonly Color Cap = new Color(0.65f, 0.16f, 0.08f);
        private static readonly Color Stone = new Color(0.55f, 0.51f, 0.42f);

        public static Mesh Bottle(Transform root, Material material)
        {
            // Each ring gives the radius and height above the centre of the grip, in millimetres.
            Mesh mesh = Spin(BottleSides, new[]
            {
                (0, -135), (39, -135), (46, -128), (46, -90), (46, 1),
                (46, 60), (43, 74), (23, 99), (18, 110), (18, 160), (22, 160), (22, 174), (0, 174)
            });
            var renderer = Attach(root, mesh, material);
            Tint(renderer, 0, Glass);
            Tint(renderer, 1, Label);
            Tint(renderer, 2, Cap);
            return mesh;
        }

        public static Mesh Pebble(Transform root, Material material)
        {
            Mesh mesh = Spin(StoneSides, new[] { (0, -39), (46, -25), (55, 7), (39, 31), (0, 41) });
            Tint(Attach(root, mesh, material), 0, Stone);
            return mesh;
        }

        private static MeshRenderer Attach(Transform root, Mesh mesh, Material material)
        {
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            var materials = new Material[mesh.subMeshCount];
            System.Array.Fill(materials, material);
            renderer.sharedMaterials = materials;
            return renderer;
        }

        private static void Tint(MeshRenderer renderer, int slot, Color color)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            properties.SetFloat("_Metallic", 0f);
            properties.SetFloat("_Smoothness", color == Glass ? 0.9f : 0.28f);
            renderer.SetPropertyBlock(properties, slot);
        }

        private static Mesh Spin(int sides, (int Radius, int Height)[] rings)
        {
            var vertices = new List<Vector3>();
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int ring = 0; ring < rings.Length; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    float angle = 2f * Mathf.PI * side / sides;
                    float radius = rings[ring].Radius * Millimetre;
                    if (sides == StoneSides)
                    {
                        radius *= 1f + 0.19f * Mathf.Sin(side * 3f + ring);
                    }

                    vertices.Add(new Vector3(radius * Mathf.Cos(angle), rings[ring].Height * Millimetre, radius * Mathf.Sin(angle)));
                    if (ring == 0)
                    {
                        continue;
                    }

                    int lower = (ring - 1) * sides + side;
                    int next = (ring - 1) * sides + (side + 1) % sides;
                    int slot = sides == StoneSides ? 0 : ring == 4 ? 1 : ring >= 10 ? 2 : 0;
                    triangles[slot].AddRange(new[] { lower, lower + sides, next, next, lower + sides, next + sides });
                }
            }

            var mesh = new Mesh { name = sides == StoneSides ? "Pebble" : "Bottle" };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = sides == StoneSides ? 1 : triangles.Length;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                mesh.SetTriangles(triangles[i], i);
            }

            mesh.RecalculateNormals();
            return mesh;
        }

        public static Mesh Shard(Transform root, Material material)
        {
            var mesh = new Mesh
            {
                name = "Glass fragment",
                vertices = new[] { Vector3.zero, new Vector3(0.08f, 0.01f, 0f), new Vector3(0.03f, 0f, 0.05f), new Vector3(0.02f, 0.014f, 0.02f) },
                triangles = new[] { 0, 1, 2, 0, 3, 1, 1, 3, 2, 2, 3, 0 }
            };
            mesh.RecalculateNormals();
            Tint(Attach(root, mesh, material), 0, Glass);
            return mesh;
        }
    }
}

using System;
using System.Collections.Generic;
using Stilargo.Core.City.Ground;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Draws the worn ground of the whole map: a mesh a few centimetres above the flat ground people walk on, and a mask
    /// that tells the layered ground material where paving, soil and grass lie. It has no collider and is left out of
    /// the NavMesh, so walking and clicking stay on the flat ground.
    /// </summary>
    internal sealed class WornGround
    {
        private const float QuadMetres = 1f;
        private const int QuadsPerChunk = 34;
        private const string MaskProperty = "_LayerMaskMap";

        // Clears everything that ends level with the flat ground, such as the stone strip behind the quays: at the same
        // height it would show through in dashes.
        private const float LiftMetres = 0.015f;
        private static readonly Vector4 TangentEast = new Vector4(1f, 0f, 0f, -1f);

        private readonly GroundWearPlan _plan;
        private readonly Func<float, float, bool> _isOpenWater;
        private readonly float _widthMetres;
        private readonly float _depthMetres;

        /// <param name="plan">Where what lies, and how high.</param>
        /// <param name="isOpenWater">Tells where there is no ground at all, given east and north in metres.</param>
        public WornGround(GroundWearPlan plan, Func<float, float, bool> isOpenWater)
        {
            _plan = plan ?? throw new ArgumentNullException(nameof(plan));
            _isOpenWater = isOpenWater ?? throw new ArgumentNullException(nameof(isOpenWater));
            _widthMetres = plan.Width * plan.StepMetres;
            _depthMetres = plan.Depth * plan.StepMetres;
        }

        public void Build(Material layered, Transform parent)
        {
            if (layered == null)
            {
                throw new ArgumentNullException(nameof(layered));
            }

            var root = new GameObject("Worn Ground");
            root.transform.SetParent(parent, false);
            PropFactory.IgnoredByNavigation(root);
            var material = new Material(layered);
            material.SetTexture(MaskProperty, CreateMask());
            for (int south = 0; south * QuadMetres < _depthMetres; south += QuadsPerChunk)
            {
                for (int west = 0; west * QuadMetres < _widthMetres; west += QuadsPerChunk)
                {
                    AddChunk(root.transform, material, west, south);
                }
            }
        }

        // Red, green and blue weigh the paving, soil and grass layers over the cobbles; alpha weighs the cobbles.
        private Texture2D CreateMask()
        {
            var pixels = new Color32[_plan.Width * _plan.Depth];
            for (int z = 0; z < _plan.Depth; z++)
            {
                for (int x = 0; x < _plan.Width; x++)
                {
                    GroundWear wear = _plan.At(x, z);
                    pixels[(z * _plan.Width) + x] = new Color(wear.Paving, wear.Soil, wear.Grass, 1f);
                }
            }

            var mask = new Texture2D(_plan.Width, _plan.Depth, TextureFormat.RGBA32, true, true)
            {
                name = "Ground Wear Mask",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            mask.SetPixels32(pixels);
            mask.Apply(true, true);
            return mask;
        }

        private void AddChunk(Transform parent, Material material, int west, int south)
        {
            List<int> triangles = Triangles(west, south);
            if (triangles.Count == 0)
            {
                return;
            }

            var chunk = new GameObject("Ground Chunk");
            chunk.transform.SetParent(parent, false);
            chunk.AddComponent<MeshFilter>().sharedMesh = CreateMesh(west, south, triangles);
            MeshRenderer renderer = chunk.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private Mesh CreateMesh(int west, int south, List<int> triangles)
        {
            const int Side = QuadsPerChunk + 1;
            var vertices = new Vector3[Side * Side];
            var normals = new Vector3[vertices.Length];
            var tangents = new Vector4[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            for (int index = 0; index < vertices.Length; index++)
            {
                float east = Math.Min(_widthMetres, (west + (index % Side)) * QuadMetres);
                float north = Math.Min(_depthMetres, (south + (index / Side)) * QuadMetres);
                vertices[index] = new Vector3(east, LiftMetres + _plan.HeightAt(east, north), north);
                normals[index] = NormalAt(east, north);
                tangents[index] = TangentEast;
                uvs[index] = new Vector2(east / _widthMetres, north / _depthMetres);
            }

            var mesh = new Mesh { name = "Worn Ground", vertices = vertices, normals = normals, tangents = tangents, uv = uvs };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private List<int> Triangles(int west, int south)
        {
            const int Side = QuadsPerChunk + 1;
            var triangles = new List<int>();
            for (int z = 0; z < QuadsPerChunk; z++)
            {
                for (int x = 0; x < QuadsPerChunk; x++)
                {
                    float east = (west + x + 0.5f) * QuadMetres;
                    float north = (south + z + 0.5f) * QuadMetres;
                    if (east > _widthMetres || north > _depthMetres || _isOpenWater(east, north))
                    {
                        continue;
                    }

                    int corner = (z * Side) + x;
                    triangles.AddRange(new[] { corner, corner + Side, corner + 1, corner + 1, corner + Side, corner + Side + 1 });
                }
            }

            return triangles;
        }

        private Vector3 NormalAt(float east, float north)
        {
            float slopeEast = _plan.HeightAt(east + QuadMetres, north) - _plan.HeightAt(east - QuadMetres, north);
            float slopeNorth = _plan.HeightAt(east, north + QuadMetres) - _plan.HeightAt(east, north - QuadMetres);
            return new Vector3(-slopeEast, 2f * QuadMetres, -slopeNorth).normalized;
        }
    }
}

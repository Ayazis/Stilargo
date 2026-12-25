using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// A map of what stands in one water, seen from above and drawn once: the real outline of every wreck, post and stone
    /// at the waterline. Waves break on it; between reeds they only tire.
    /// </summary>
    internal sealed class WaterObstacles : IDisposable
    {
        private const string ShaderPath = "WaterObstacle";
        private const string PlantShaderName = "Stilargo/HDRP/LeafFlutter";
        private const float CellMetres = 0.1f;
        private const int MaxCells = 4096;
        private const float SliceBelowMetres = 0.55f;
        private const float SliceAboveMetres = 0.08f;
        private const float SolidStrength = 1f;
        private const float ReedStrength = 0.06f;

        // Metres sideways per metre of height, so posts up to a third of a metre thick are filled in.
        private const float Lean = 0.3f;

        private static readonly int WaterArea = Shader.PropertyToID("_WaterArea");
        private static readonly int WaterSlice = Shader.PropertyToID("_WaterSlice");
        private static readonly int LeanProperty = Shader.PropertyToID("_Lean");
        private static readonly int Solidity = Shader.PropertyToID("_Solidity");
        private static readonly Vector2[] Leanings = { Vector2.zero, new Vector2(Lean, 0f), new Vector2(-Lean, 0f), new Vector2(0f, Lean), new Vector2(0f, -Lean) };

        private readonly GroundRect _water;
        private readonly float _levelMetres;

        public WaterObstacles(GroundRect water, float levelMetres)
        {
            _water = water;
            _levelMetres = levelMetres;
            Map = new RenderTexture(CellsFor(water.Width), CellsFor(water.Depth), 0, GraphicsFormat.R8_UNorm) { name = "Water obstacles", wrapMode = TextureWrapMode.Clamp };
            Map.Create();
            Draw(Array.Empty<MeshRenderer>());
        }

        public RenderTexture Map { get; }

        /// <summary>Puts those of <paramref name="objects"/> that stand in the water on the map, instead of what was on it.</summary>
        public int Draw(IEnumerable<MeshRenderer> objects)
        {
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null)
            {
                throw new InvalidOperationException($"The water obstacle shader is missing from Resources/{ShaderPath}.");
            }

            var material = new Material(shader);
            using var commands = new CommandBuffer { name = "Water obstacles" };
            commands.SetRenderTarget(Map);
            commands.ClearRenderTarget(false, true, Color.clear);
            commands.SetGlobalVector(WaterArea, new Vector4(_water.MinX, _water.MinZ, _water.Width, _water.Depth));
            commands.SetGlobalVector(WaterSlice, new Vector4(_levelMetres, SliceBelowMetres, SliceAboveMetres, 0f));
            int drawn = 0;
            foreach (MeshRenderer standing in objects)
            {
                if (IsInWater(standing.bounds) && standing.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                {
                    commands.SetGlobalFloat(Solidity, IsPlant(standing) ? ReedStrength : SolidStrength);
                    DrawLeaning(commands, standing, (filter.sharedMesh, material));
                    drawn++;
                }
            }

            Graphics.ExecuteCommandBuffer(commands);
            CoreUtils.Destroy(material);
            return drawn;
        }

        public void Dispose()
        {
            Map.Release();
            CoreUtils.Destroy(Map);
        }

        private static void DrawLeaning(CommandBuffer commands, MeshRenderer standing, (Mesh Mesh, Material Material) look)
        {
            foreach (Vector2 lean in Leanings)
            {
                commands.SetGlobalVector(LeanProperty, lean);
                for (int part = 0; part < look.Mesh.subMeshCount; part++)
                {
                    commands.DrawMesh(look.Mesh, standing.localToWorldMatrix, look.Material, part);
                }
            }
        }

        private static bool IsPlant(MeshRenderer standing)
        {
            return standing.sharedMaterial != null && standing.sharedMaterial.shader.name == PlantShaderName;
        }

        private bool IsInWater(Bounds bounds)
        {
            return bounds.min.y < _levelMetres + SliceAboveMetres && bounds.max.y > _levelMetres - SliceBelowMetres
                && bounds.max.x > _water.MinX && bounds.min.x < _water.MaxX && bounds.max.z > _water.MinZ && bounds.min.z < _water.MaxZ;
        }

        private static int CellsFor(float metres)
        {
            return Mathf.Clamp(Mathf.CeilToInt(metres / CellMetres), 1, MaxCells);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>
    /// The outdoor fog with soft edges between its cells, as the full-screen pass reads it: the newest state and the one
    /// before, to fade between. The edges are softened here, once per refresh and on the small map; doing it per pixel of
    /// the screen took 50 texture reads for each of a 4K frame's pixels.
    /// </summary>
    public sealed class SoftFogMap : IDisposable
    {
        private const string SoftenPassName = "Soften";

        // Finer than the cells, so the soft edge stays smooth when the camera is close.
        private const int TexelsPerCell = 2;
        private const int TriangleCorners = 3;

        private static readonly int CellsId = Shader.PropertyToID("_FogCells");
        private static readonly int FogMapId = Shader.PropertyToID("_FogMap");
        private static readonly int PreviousFogMapId = Shader.PropertyToID("_PreviousFogMap");

        private readonly Material _screen;
        private readonly int _softenPass;
        private readonly Texture2D _cells;
        private readonly CommandBuffer _soften = new CommandBuffer { name = "Soften fog of war" };
        private RenderTexture _newest;
        private RenderTexture _previous;

        /// <param name="screen">The full-screen pass's material; gets the maps, and softens them with its second pass.</param>
        public SoftFogMap(Material screen, Vector2Int cells)
        {
            _screen = screen != null ? screen : throw new ArgumentNullException(nameof(screen));
            _softenPass = screen.FindPass(SoftenPassName);
            if (_softenPass < 0)
            {
                throw new ArgumentException($"Shader '{screen.shader.name}' has no pass '{SoftenPassName}'.", nameof(screen));
            }

            _cells = new Texture2D(cells.x, cells.y, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _newest = CreateMap(cells * TexelsPerCell);
            _previous = CreateMap(cells * TexelsPerCell);
        }

        /// <summary>False once the graphics card has dropped the maps; the next <see cref="Show"/> brings them back.</summary>
        public bool IsIntact => _newest.IsCreated() && _previous.IsCreated();

        /// <summary>Makes these cell colours the newest state; what was newest becomes the previous one.</summary>
        public void Show(Color32[] cells)
        {
            _cells.SetPixelData(cells, 0);
            _cells.Apply(false);
            (_newest, _previous) = (_previous, _newest);
            _soften.Clear();
            _soften.SetGlobalTexture(CellsId, _cells);
            _soften.SetRenderTarget(_newest, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            _soften.DrawProcedural(Matrix4x4.identity, _screen, _softenPass, MeshTopology.Triangles, TriangleCorners);
            Graphics.ExecuteCommandBuffer(_soften);
            _screen.SetTexture(FogMapId, _newest);
            _screen.SetTexture(PreviousFogMapId, _previous);
        }

        public void Dispose()
        {
            _soften.Release();
            CoreUtils.Destroy(_cells);
            Destroy(_newest);
            Destroy(_previous);
        }

        // 16 bits a channel: with 8, the dark edge shows steps when zoomed in.
        private static RenderTexture CreateMap(Vector2Int size)
        {
            var map = new RenderTexture(size.x, size.y, 0, GraphicsFormat.R16G16B16A16_UNorm)
            {
                name = "Soft fog of war",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            map.Create();
            return map;
        }

        private static void Destroy(RenderTexture map)
        {
            map.Release();
            CoreUtils.Destroy(map);
        }
    }
}

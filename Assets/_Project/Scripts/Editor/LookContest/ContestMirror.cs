using Stilargo.Gameplay.Rendering;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Stilargo.Editor.LookContest
{
    /// <summary>
    /// Draws the scene as a flat horizontal mirror shows it to a camera, into a texture the wear shader reads. The eye
    /// goes as far below the plane as it was above it; what it sees is the reflection, upside down.
    /// </summary>
    internal sealed class ContestMirror
    {
        // Enough for the sky's light to arrive; the picture itself has no history.
        private const int Frames = 4;

        private static readonly int MirrorMap = Shader.PropertyToID("_MirrorMap");

        private readonly Material _surface;
        private readonly float _heightMetres;

        /// <param name="surface">The flat, mirroring material, on <c>Stilargo/HDRP/Weathered</c>.</param>
        public ContestMirror(Material surface, float heightMetres)
        {
            _surface = surface;
            _heightMetres = heightMetres;
        }

        public RenderTexture Draw(Camera viewer)
        {
            RenderTexture seen = viewer.targetTexture;
            // Light in nits, before exposure, so the shader can add it like any glowing surface.
            var drawn = new RenderTexture(seen.width, seen.height, 24, GraphicsFormat.R16G16B16A16_SFloat);
            var picture = new RenderTexture(seen.width, seen.height, 0, GraphicsFormat.R16G16B16A16_SFloat)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            _surface.SetTexture(MirrorMap, null);
            var item = new GameObject("Mirror");
            Camera mirror = item.AddComponent<Camera>();
            mirror.CopyFrom(viewer);
            mirror.enabled = false;
            mirror.targetTexture = drawn;
            MirrorView.Place(mirror, viewer, _heightMetres);
            MirrorView.Simplify(mirror);
            for (int frame = 0; frame < Frames; frame++)
            {
                mirror.Render();
                AsyncGPUReadback.WaitAllRequests();
            }

            Graphics.Blit(drawn, picture);
            Object.DestroyImmediate(item);
            drawn.Release();
            Debug.Log($"[LookContest] mirror at {_heightMetres} m holds {MeanNits(picture):0} nits on average");
            _surface.SetTexture(MirrorMap, picture);
            return picture;
        }

        // A black mirror looks like dark water, so say what it holds.
        private static float MeanNits(RenderTexture picture)
        {
            AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(picture, 0, TextureFormat.RGBAFloat);
            request.WaitForCompletion();
            double sum = 0;
            Unity.Collections.NativeArray<Color> pixels = request.GetData<Color>();
            foreach (Color pixel in pixels)
            {
                sum += pixel.maxColorComponent;
            }

            return (float)(sum / pixels.Length);
        }
    }
}

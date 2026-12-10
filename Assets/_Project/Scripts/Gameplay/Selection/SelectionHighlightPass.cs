using System;
using System.Collections.Generic;
using Stilargo.Core.Selection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>
    /// Draws the white outline around the hovered object and the white flash on newly selected ones. The objects are
    /// marked in the custom buffer first, then a full-screen pass draws the outline around the marks and the flash on them.
    /// Runs before post processing, at render resolution, so it lines up with the depth buffer even with an upscaler.
    /// </summary>
    public sealed class SelectionHighlightPass : CustomPass
    {
        private const int MaskPass = 0;
        private const int OutlinePass = 1;

        private static readonly int OutlineId = Shader.PropertyToID("_HighlightOutline");
        private static readonly int FillId = Shader.PropertyToID("_HighlightFill");
        private static readonly int MaskId = Shader.PropertyToID("_HighlightMask");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidthPixels");
        private static readonly int OutlineOpacityId = Shader.PropertyToID("_OutlineOpacity");
        private static readonly int BrightnessId = Shader.PropertyToID("_HighlightBrightness");

        private readonly List<HighlightDraw> _draws = new List<HighlightDraw>();
        private readonly Shader _shader;
        private readonly HighlightSettings _settings;
        private Material _material;

        public SelectionHighlightPass(Shader shader, HighlightSettings settings)
        {
            if (shader == null)
            {
                throw new ArgumentNullException(nameof(shader));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            name = "Selection highlight";
            _shader = shader;
            _settings = settings;
        }

        /// <summary>Replaces what is drawn from the next frame on.</summary>
        public void Show(IReadOnlyList<HighlightDraw> draws)
        {
            if (draws == null)
            {
                throw new ArgumentNullException(nameof(draws));
            }

            _draws.Clear();
            for (int i = 0; i < draws.Count; i++)
            {
                _draws.Add(draws[i]);
            }
        }

        // HDRP calls this again after a Cleanup (the volume was switched off and on), so the material is made here.
        protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
        {
            _material = CoreUtils.CreateEngineMaterial(_shader);
            _material.SetFloat(OutlineWidthId, _settings.OutlineWidthPixels);
            _material.SetFloat(OutlineOpacityId, _settings.OutlineOpacity);
            _material.SetFloat(BrightnessId, _settings.Brightness);
        }

        protected override void Execute(CustomPassContext ctx)
        {
            if (_draws.Count == 0 || _material == null)
            {
                return;
            }

            RTHandle mask = ctx.customColorBuffer.Value;
            CoreUtils.SetRenderTarget(ctx.cmd, mask, ctx.cameraDepthBuffer, ClearFlag.Color, Color.clear);
            foreach (HighlightDraw draw in _draws)
            {
                DrawMask(ctx.cmd, draw);
            }

            CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer, ClearFlag.None);
            ctx.propertyBlock.SetTexture(MaskId, mask);
            CoreUtils.DrawFullScreen(ctx.cmd, _material, ctx.propertyBlock, OutlinePass);
        }

        protected override void Cleanup()
        {
            CoreUtils.Destroy(_material);
            _material = null;
        }

        private void DrawMask(CommandBuffer cmd, HighlightDraw draw)
        {
            cmd.SetGlobalFloat(OutlineId, draw.Outline);
            cmd.SetGlobalFloat(FillId, draw.Fill);
            foreach (Renderer renderer in draw.Renderers)
            {
                if (!IsDrawable(renderer))
                {
                    continue;
                }

                int submeshCount = renderer.sharedMaterials.Length;
                for (int submesh = 0; submesh < submeshCount; submesh++)
                {
                    cmd.DrawRenderer(renderer, _material, submesh, MaskPass);
                }
            }
        }

        // Hidden by the fog, switched off, or culled (other LOD levels, off screen): nothing to mark.
        private static bool IsDrawable(Renderer renderer)
        {
            return renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.isVisible;
        }
    }
}

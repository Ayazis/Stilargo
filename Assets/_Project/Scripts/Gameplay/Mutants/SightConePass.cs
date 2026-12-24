using System;
using System.Collections.Generic;
using Stilargo.Core.Mutants;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Draws the sight cones on the floor, after post processing so exposure and tonemapping leave their colours alone.</summary>
    public sealed class SightConePass : CustomPass
    {
        private static readonly int ColorId = Shader.PropertyToID("_ConeColor");
        private static readonly int RangeId = Shader.PropertyToID("_RangeMetres");
        private static readonly int NoticedId = Shader.PropertyToID("_NoticedMetres");
        private static readonly int UnnoticedShareId = Shader.PropertyToID("_UnnoticedShare");

        private readonly Shader _shader;
        private readonly SightConeSettings _settings;
        private readonly IReadOnlyList<SightConeMesh> _cones;
        private Material _material;

        /// <param name="cones">A live list: whatever is in it gets drawn.</param>
        public SightConePass(Shader shader, SightConeSettings settings, IReadOnlyList<SightConeMesh> cones)
        {
            _shader = shader != null ? shader : throw new ArgumentNullException(nameof(shader));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _cones = cones ?? throw new ArgumentNullException(nameof(cones));
            name = "Sight cones";
            // The shader compares depths itself: with an upscaler the depth buffer is smaller than the picture.
            targetDepthBuffer = TargetBuffer.None;
        }

        // HDRP calls this again after a Cleanup (the volume was switched off and on), so the material is made here.
        protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
        {
            _material = CoreUtils.CreateEngineMaterial(_shader);
        }

        protected override void Execute(CustomPassContext ctx)
        {
            if (_material == null)
            {
                return;
            }

            _material.SetFloat(UnnoticedShareId, _settings.UnnoticedOpacityShare);
            foreach (SightConeMesh cone in _cones)
            {
                Color color = cone.Color;
                color.a = _settings.Opacity;
                ctx.propertyBlock.SetVector(ColorId, color);
                ctx.propertyBlock.SetFloat(RangeId, cone.RangeMetres);
                ctx.propertyBlock.SetFloat(NoticedId, cone.NoticedMetres);
                ctx.cmd.DrawMesh(cone.Mesh, Matrix4x4.identity, _material, 0, 0, ctx.propertyBlock);
            }
        }

        protected override void Cleanup()
        {
            CoreUtils.Destroy(_material);
            _material = null;
        }
    }
}

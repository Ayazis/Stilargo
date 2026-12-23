using System;
using System.Collections.Generic;
using Stilargo.Core.Sound;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Sound
{
    /// <summary>
    /// Draws the running sound waves over the fog of war, so a sound can be followed into rooms nobody has seen yet.
    /// </summary>
    public sealed class SoundWavePass : CustomPass
    {
        // Sounds quieter than this get the calm colour; from there it warms up to the warning colour.
        private const float QuietNoiseMetres = 3f;

        // Pale on purpose: the waves are a detail on the floor, not a warning light.
        private static readonly Color QuietColor = new Color(0.82f, 0.9f, 0.95f);
        private static readonly Color MediumColor = new Color(0.95f, 0.88f, 0.76f);
        private static readonly Color LoudColor = new Color(0.95f, 0.74f, 0.64f);

        private static readonly int ColorId = Shader.PropertyToID("_WaveColor");
        private static readonly int AgeId = Shader.PropertyToID("_AgeSeconds");
        private static readonly int RadiusId = Shader.PropertyToID("_RadiusMetres");
        private static readonly int SpeedId = Shader.PropertyToID("_WaveSpeed");
        private static readonly int RhythmId = Shader.PropertyToID("_WavesPerSecond");
        private static readonly int StepId = Shader.PropertyToID("_LoudnessStepSeconds");
        private static readonly int LoudnessId = Shader.PropertyToID("_Loudness");
        private static readonly int DepthScaleId = Shader.PropertyToID("_DepthScale");

        private readonly Shader _shader;
        private readonly SoundTravelSettings _settings;
        private readonly IReadOnlyList<SoundWaveMesh> _waves;
        private readonly Gradient _colorByLoudness;
        private Material _material;

        /// <param name="waves">A live list: whatever is in it gets drawn.</param>
        public SoundWavePass(Shader shader, SoundTravelSettings settings, IReadOnlyList<SoundWaveMesh> waves)
        {
            _shader = shader != null ? shader : throw new ArgumentNullException(nameof(shader));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _waves = waves ?? throw new ArgumentNullException(nameof(waves));
            _colorByLoudness = CreateGradient();
            name = "Sound waves";
            // The shader compares depths itself: with an upscaler the depth buffer is smaller than the picture.
            targetDepthBuffer = TargetBuffer.None;
        }

        /// <summary>How long the sound lasts, plus the time its last wave takes to run out.</summary>
        public float LifeSecondsOf(SoundWaveMesh wave)
        {
            return wave.Loudness.Seconds + (wave.RadiusMetres / _settings.WaveSpeedFor(wave.RadiusMetres));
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

            _material.SetFloat(DepthScaleId, DynamicResolutionHandler.instance.GetCurrentScale());
            _material.SetFloat(RhythmId, _settings.WavesPerSecond);
            _material.SetFloat(StepId, LoudnessTrack.StepSeconds);
            foreach (SoundWaveMesh wave in _waves)
            {
                float loudness = Mathf.InverseLerp(QuietNoiseMetres, _settings.LoudNoiseMetres, wave.RadiusMetres);
                Color color = _colorByLoudness.Evaluate(loudness);
                color.a = _settings.WaveOpacity;
                ctx.propertyBlock.SetVector(ColorId, color);
                ctx.propertyBlock.SetFloat(AgeId, wave.AgeSeconds);
                ctx.propertyBlock.SetFloat(RadiusId, wave.RadiusMetres);
                ctx.propertyBlock.SetFloat(SpeedId, _settings.WaveSpeedFor(wave.RadiusMetres));
                ctx.propertyBlock.SetFloatArray(LoudnessId, wave.Loudness.Steps);
                ctx.cmd.DrawMesh(wave.Mesh, Matrix4x4.identity, _material, 0, 0, ctx.propertyBlock);
            }
        }

        protected override void Cleanup()
        {
            CoreUtils.Destroy(_material);
            _material = null;
        }

        private static Gradient CreateGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(QuietColor, 0f), new GradientColorKey(MediumColor, 0.5f), new GradientColorKey(LoudColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f) });
            return gradient;
        }
    }
}

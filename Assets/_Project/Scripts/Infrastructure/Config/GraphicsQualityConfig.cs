using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using ShadowQuality = Stilargo.Core.Rendering.ShadowQuality;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// How a <see cref="GraphicsQuality"/> is written in <c>Graphics.json</c>'s presets and in the player's saved
    /// choices. Upscaler: off, fsr2 or dlss. Shadow quality: low, medium or high. Water quality: basic, high or ultra.
    /// Mesh detail: how many rendered pixels a simpler model may be off; higher is coarser.
    /// </summary>
    [Serializable]
    public sealed class GraphicsQualityConfig
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string upscaler = "dlss";
        [SerializeField] private float renderScalePercent = 67f;
        [SerializeField] private string shadowQuality = "high";
        [SerializeField] private string waterQuality = "high";
        [SerializeField] private bool isBounceLightOn = true;
        [SerializeField] private bool isVolumetricFogOn = true;
        [SerializeField] private bool areContactShadowsOn = true;
        [SerializeField] private bool isAmbientOcclusionOn = true;
        [SerializeField] private bool areReflectionsOn = true;
        [SerializeField] private float meshDetailErrorPixels = MeshDetail.DefaultErrorPixels;
        [SerializeField] private float plantDistancePercent = SceneDetail.DefaultPlantDistancePercent;

        public static GraphicsQualityConfig From(GraphicsQuality quality)
        {
            if (quality == null)
            {
                throw new ArgumentNullException(nameof(quality));
            }

            return new GraphicsQualityConfig
            {
                upscaler = EnumKeys.KeyOf(quality.Upscaling.Upscaler),
                renderScalePercent = quality.Upscaling.RenderScalePercent,
                shadowQuality = EnumKeys.KeyOf(quality.Shadows),
                waterQuality = EnumKeys.KeyOf(quality.Water),
                isBounceLightOn = quality.IsOn(GraphicsEffects.BounceLight),
                isVolumetricFogOn = quality.IsOn(GraphicsEffects.VolumetricFog),
                areContactShadowsOn = quality.IsOn(GraphicsEffects.ContactShadows),
                isAmbientOcclusionOn = quality.IsOn(GraphicsEffects.AmbientOcclusion),
                areReflectionsOn = quality.IsOn(GraphicsEffects.Reflections),
                meshDetailErrorPixels = quality.Scene.Models.ErrorPixels,
                plantDistancePercent = quality.Scene.PlantDistancePercent
            };
        }

        /// <exception cref="ArgumentException">A value is missing or out of range.</exception>
        public GraphicsQuality ToQuality()
        {
            var upscaling = new UpscalingChoice(EnumKeys.Parse<Upscaler>(upscaler, nameof(upscaler)), renderScalePercent);
            return new GraphicsQuality(upscaling, Effects(), EnumKeys.Parse<ShadowQuality>(shadowQuality, nameof(shadowQuality)))
                .WithWater(EnumKeys.Parse<WaterQuality>(waterQuality, nameof(waterQuality)))
                .WithScene(new SceneDetail(new MeshDetail(meshDetailErrorPixels), plantDistancePercent));
        }

        private GraphicsEffects Effects()
        {
            GraphicsEffects effects = GraphicsEffects.None;
            effects |= isBounceLightOn ? GraphicsEffects.BounceLight : GraphicsEffects.None;
            effects |= isVolumetricFogOn ? GraphicsEffects.VolumetricFog : GraphicsEffects.None;
            effects |= areContactShadowsOn ? GraphicsEffects.ContactShadows : GraphicsEffects.None;
            effects |= isAmbientOcclusionOn ? GraphicsEffects.AmbientOcclusion : GraphicsEffects.None;
            effects |= areReflectionsOn ? GraphicsEffects.Reflections : GraphicsEffects.None;
            return effects;
        }
    }
}

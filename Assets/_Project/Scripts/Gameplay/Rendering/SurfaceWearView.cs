using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Hands the wear settings to the wear shaders (<c>Art/Shaders/WearNoise.hlsl</c>), once for every material.</summary>
    public static class SurfaceWearView
    {
        private static readonly int WearAmounts = Shader.PropertyToID("_WearAmounts");

        public static void Apply(SurfaceWearSettings settings)
        {
            Shader.SetGlobalVector(WearAmounts, ShaderValuesOf(settings ?? throw new ArgumentNullException(nameof(settings))));
        }

        /// <summary>Damp, puddle shift, puddle smoothness and paving brightness.</summary>
        public static Vector4 ShaderValuesOf(SurfaceWearSettings settings)
        {
            return new Vector4(settings.DampShare, settings.PuddleShift, settings.PuddleSmoothness, settings.PavingBrightness);
        }
    }
}

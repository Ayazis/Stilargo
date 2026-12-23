using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Hands the wind to the leaf shader (<c>Art/Shaders/LeafFlutter.hlsl</c>), which moves the leaves on the GPU. One
    /// global value serves every tree, so there is nothing to update per frame.
    /// </summary>
    public static class LeafFlutter
    {
        private const float MetresPerCentimetre = 0.01f;
        private const float FullTurn = Mathf.PI * 2f;
        private static readonly int FlutterProperty = Shader.PropertyToID("_LeafFlutter");

        public static void Apply(WindSettings settings)
        {
            Shader.SetGlobalVector(FlutterProperty, ShaderValuesOf(settings ?? throw new ArgumentNullException(nameof(settings))));
        }

        /// <summary>Reach in metres, flutter and gust speed in radians per second, and the gusts' share; zero without wind.</summary>
        public static Vector4 ShaderValuesOf(WindSettings settings)
        {
            if (!settings.IsEnabled)
            {
                return Vector4.zero;
            }

            return new Vector4(
                settings.LeafFlutterCentimetres * MetresPerCentimetre,
                FullTurn / settings.LeafFlutterPeriodSeconds,
                FullTurn / settings.GustPeriodSeconds,
                settings.GustShare);
        }
    }
}

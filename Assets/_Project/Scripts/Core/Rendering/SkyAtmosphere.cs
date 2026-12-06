using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// The air of a <see cref="LightingPreset"/>: how far one sees through the haze, whether the haze catches light
    /// shafts (volumetric fog) and whether volumetric clouds cover the sky.
    /// </summary>
    public sealed class SkyAtmosphere
    {
        public const float DefaultFogMeanFreePathMetres = 1000f;
        private const float MinFogMeanFreePathMetres = 1f;

        public static readonly SkyAtmosphere Clear = new SkyAtmosphere(DefaultFogMeanFreePathMetres);

        public SkyAtmosphere(float fogMeanFreePathMetres)
        {
            if (!(fogMeanFreePathMetres >= MinFogMeanFreePathMetres) || float.IsInfinity(fogMeanFreePathMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(fogMeanFreePathMetres), fogMeanFreePathMetres, $"Must be at least {MinFogMeanFreePathMetres} m.");
            }

            FogMeanFreePathMetres = fogMeanFreePathMetres;
        }

        /// <summary>Distance at which the fog has dimmed light to about a third; lower is thicker (morning mist ~200 m).</summary>
        public float FogMeanFreePathMetres { get; }

        public bool IsVolumetricFogEnabled { get; private set; }

        public bool AreCloudsEnabled { get; private set; }

        public SkyAtmosphere WithVolumetricFog()
        {
            IsVolumetricFogEnabled = true;
            return this;
        }

        public SkyAtmosphere WithClouds()
        {
            AreCloudsEnabled = true;
            return this;
        }
    }
}

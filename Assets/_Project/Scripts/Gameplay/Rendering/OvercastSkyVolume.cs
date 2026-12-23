using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Swaps the computed blue sky for the scanned overcast one in a volume profile, at a given brightness.</summary>
    internal sealed class OvercastSkyVolume
    {
        private readonly VisualEnvironment _environment;
        private readonly HDRISky _sky;
        private readonly float _luxAtFullMultiplier;

        public OvercastSkyVolume(VolumeProfile profile, OvercastSky image)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            _luxAtFullMultiplier = image.Lux;
            _environment = profile.Add<VisualEnvironment>();
            _sky = profile.Add<HDRISky>();
            _sky.hdriSky.Override(image.Image);
            _sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
        }

        /// <param name="lux">Light on open ground; 0 brings the blue sky back.</param>
        public void Apply(float lux)
        {
            SkyType type = lux > 0f ? SkyType.HDRI : SkyType.PhysicallyBased;
            _environment.skyType.Override((int)type);
            _sky.multiplier.Override(lux / _luxAtFullMultiplier);
        }
    }
}

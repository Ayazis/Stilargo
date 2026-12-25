using System;
using System.Linq;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using HdrpFog = UnityEngine.Rendering.HighDefinition.Fog;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// The settings only an evening needs, in a volume over the match lighting's: dusk sky, coloured haze, fixed exposure,
    /// filmic tones, bloom and stronger contact shade. A daylight preset switches the volume off, so nothing of it stays.
    /// Also tells the wear shader how bright lamp glass and lit windows are.
    /// </summary>
    internal sealed class EveningVolume : IDisposable
    {
        // Above MatchLighting's volume, below the view-fitted shadows' and the graphics menu's.
        private const float OverridePriority = 950f;

        private const float BloomSpread = 0.7f;

        // Twice HDRP's usual slices, blended over time: seen from above, thin mist showed the slices as rings on the canal.
        // Across the picture one cell per 12 pixels is enough for something this soft; HDRP's 8 took 1 to 2 ms more.
        private const float LitAirResolutionPercent = 100f / 12f;
        private const int LitAirSlices = 128;

        private static readonly Color LitAirColour = new Color(0.78f, 0.82f, 0.9f);
        private static readonly Color BulbColour = new Color(1f, 0.42f, 0.08f);
        private static readonly Color WindowColour = new Color(1f, 0.35f, 0.06f);
        private static readonly int LampGlow = Shader.PropertyToID("_LampGlow");
        private static readonly int WindowGlow = Shader.PropertyToID("_WindowGlow");

        private readonly GameObject _holder;
        private readonly Volume _volume;
        private readonly VolumeProfile _profile;

        public EveningVolume(Transform parent, Cubemap duskSky)
        {
            if (duskSky == null)
            {
                throw new ArgumentNullException(nameof(duskSky), "The evening needs its sky. Run Stilargo → Rebuild Evening Assets.");
            }

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.Add<VisualEnvironment>().skyType.Override((int)SkyType.HDRI);
            HDRISky sky = _profile.Add<HDRISky>();
            sky.hdriSky.Override(duskSky);
            sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
            _profile.Add<Exposure>().mode.Override(ExposureMode.Fixed);
            _profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            _profile.Add<Bloom>().scatter.Override(BloomSpread);
            _profile.Add<Vignette>();
            _profile.Add<ScreenSpaceAmbientOcclusion>();
            _profile.Add<IndirectLightingController>();
            // In the dark it adds little but paints pale patches beside lamps, and it is the costliest effect there is.
            _profile.Add<GlobalIllumination>().enable.Override(false);
            AddHaze();
            _holder = new GameObject("Evening");
            _holder.transform.SetParent(parent, false);
            _volume = _holder.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = OverridePriority;
            _volume.sharedProfile = _profile;
        }

        /// <param name="evening">Null for daylight.</param>
        public void Apply(EveningLight evening)
        {
            _volume.enabled = evening != null;
            Shader.SetGlobalVector(LampGlow, evening == null ? Color.black : BulbColour * evening.BulbNits);
            Shader.SetGlobalVector(WindowGlow, evening == null ? Color.black : WindowColour * evening.WindowNits);
            if (evening == null)
            {
                return;
            }

            Part<HDRISky>().multiplier.Override(evening.SkyNits);
            Part<Exposure>().fixedExposure.Override(evening.ExposureEv);
            IndirectLightingController indirect = Part<IndirectLightingController>();
            indirect.indirectDiffuseLightingMultiplier.Override(evening.AmbientShare);
            indirect.reflectionLightingMultiplier.Override(evening.AmbientShare);
            LinearColor haze = evening.Haze.Color;
            Part<HdrpFog>().color.Override(new Color(haze.R, haze.G, haze.B) * evening.Haze.Nits);
            Part<HdrpFog>().depthExtent.Override(evening.Haze.LitAirMetres);
            Part<HdrpFog>().anisotropy.Override(evening.Haze.ForwardScatter);
            Part<Bloom>().intensity.Override(evening.Finish.Bloom);
            Part<Vignette>().intensity.Override(evening.Finish.Vignette);
            Part<ScreenSpaceAmbientOcclusion>().intensity.Override(evening.Finish.ContactShade);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_holder);
            UnityEngine.Object.Destroy(_profile);
        }

        private void AddHaze()
        {
            HdrpFog fog = _profile.Add<HdrpFog>();
            fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.albedo.Override(LitAirColour);
            fog.quality.Override(ScalableSettingLevelParameter.LevelCount);
            // Its own property sets the value without marking it as overridden, and then the volume leaves it out.
            fog.parameters.OfType<FogControlParameter>().Single().Override(FogControl.Manual);
            fog.screenResolutionPercentage.Override(LitAirResolutionPercent);
            fog.volumeSliceCount.Override(LitAirSlices);
            fog.denoisingMode.Override(FogDenoisingMode.Both);
        }

        private T Part<T>() where T : VolumeComponent
        {
            _profile.TryGet(out T part);
            return part;
        }
    }
}

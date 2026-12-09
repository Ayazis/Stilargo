using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using HdrpFog = UnityEngine.Rendering.HighDefinition.Fog;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// A global volume above every other (the lighting preset's at 900, view-fitted shadows' at 1000) that only
    /// switches effects off. An effect left on sets nothing here, so the preset and the profile still decide it.
    /// </summary>
    public sealed class EffectsVolume : IDisposable
    {
        private const float OverridePriority = 1100f;
        private const float NoAmbientOcclusion = 0f;

        private readonly GameObject _holder;
        private readonly VolumeProfile _profile;
        private readonly GlobalIllumination _bounceLight;
        private readonly HdrpFog _fog;
        private readonly ContactShadows _contactShadows;
        private readonly ScreenSpaceAmbientOcclusion _ambientOcclusion;
        private readonly ScreenSpaceReflection _reflections;

        public EffectsVolume(Transform parent)
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _bounceLight = _profile.Add<GlobalIllumination>();
            _fog = _profile.Add<HdrpFog>();
            _contactShadows = _profile.Add<ContactShadows>();
            _ambientOcclusion = _profile.Add<ScreenSpaceAmbientOcclusion>();
            _reflections = _profile.Add<ScreenSpaceReflection>();
            _holder = new GameObject("Graphics Effects Volume");
            _holder.transform.SetParent(parent, false);
            Volume volume = _holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = OverridePriority;
            volume.sharedProfile = _profile;
        }

        public void Apply(GraphicsQuality quality)
        {
            if (quality == null)
            {
                throw new ArgumentNullException(nameof(quality));
            }

            SwitchOffUnless(_bounceLight.enable, quality.IsOn(GraphicsEffects.BounceLight));
            SwitchOffUnless(_fog.enableVolumetricFog, quality.IsOn(GraphicsEffects.VolumetricFog));
            SwitchOffUnless(_contactShadows.enable, quality.IsOn(GraphicsEffects.ContactShadows));
            SwitchOffUnless(_reflections.enabled, quality.IsOn(GraphicsEffects.Reflections));
            _ambientOcclusion.intensity.overrideState = !quality.IsOn(GraphicsEffects.AmbientOcclusion);
            _ambientOcclusion.intensity.value = NoAmbientOcclusion;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_holder);
            UnityEngine.Object.Destroy(_profile);
        }

        private static void SwitchOffUnless(BoolParameter parameter, bool isOn)
        {
            parameter.overrideState = !isOn;
            parameter.value = false;
        }
    }
}

using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Reads the sun's shadow cascades from the scene's global volumes (set up by the photoreal rendering settings),
    /// so the view-fitted shadows start from the same cascades instead of a copy of their values.
    /// </summary>
    public static class SceneShadowCascades
    {
        /// <summary>False while no global volume with shadow settings has registered yet.</summary>
        public static bool TryRead(LayerMask volumeLayers, out ShadowCascades cascades)
        {
            cascades = null;
            HDShadowSettings source = HighestPriorityShadowSettings(volumeLayers);
            if (source == null)
            {
                return false;
            }

            HDShadowSettings defaults = ScriptableObject.CreateInstance<HDShadowSettings>();
            try
            {
                float distance = EffectiveValue(source.maxShadowDistance, defaults.maxShadowDistance);
                int count = EffectiveValue(source.cascadeShadowSplitCount, defaults.cascadeShadowSplitCount);
                float[] splits =
                {
                    EffectiveValue(source.cascadeShadowSplit0, defaults.cascadeShadowSplit0),
                    EffectiveValue(source.cascadeShadowSplit1, defaults.cascadeShadowSplit1),
                    EffectiveValue(source.cascadeShadowSplit2, defaults.cascadeShadowSplit2)
                };
                cascades = ShadowCascades.FromSplits(distance, count, splits);
                return true;
            }
            finally
            {
                UnityEngine.Object.Destroy(defaults);
            }
        }

        private static HDShadowSettings HighestPriorityShadowSettings(LayerMask volumeLayers)
        {
            HDShadowSettings best = null;
            float bestPriority = float.NegativeInfinity;
            foreach (Volume volume in VolumeManager.instance.GetVolumes(volumeLayers))
            {
                VolumeProfile profile = volume.sharedProfile;
                bool isCandidate = volume.isGlobal && volume.isActiveAndEnabled && profile != null && volume.priority > bestPriority;
                if (isCandidate && profile.TryGet(out HDShadowSettings settings) && settings.active)
                {
                    best = settings;
                    bestPriority = volume.priority;
                }
            }

            return best;
        }

        // A parameter the profile does not override takes the component's default, as the volume stack does.
        private static T EffectiveValue<T>(VolumeParameter<T> parameter, VolumeParameter<T> fallback)
        {
            return parameter.overrideState ? parameter.value : fallback.value;
        }
    }
}

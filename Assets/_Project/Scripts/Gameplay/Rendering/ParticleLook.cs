using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Sets up a particle system's renderer for soft camera-facing puffs.</summary>
    internal static class ParticleLook
    {
        public static ParticleSystem Create(string name, Transform parent, Material material)
        {
            var particleObject = new GameObject(name);
            particleObject.transform.SetParent(parent, false);
            ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer renderer = particleObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }
    }
}

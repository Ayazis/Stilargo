using System;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// One shared particle system that throws up a small burst of dust wherever a shot lands, so firefights leave
    /// a visible trace on the street.
    /// </summary>
    public sealed class ImpactDust : MonoBehaviour
    {
        private const int PuffsPerImpact = 6;
        private const float LifetimeSeconds = 1.4f;
        private const float StartSpeedMetresPerSecond = 1.5f;
        private const float StartSizeMetres = 0.6f;
        private const float EndSizeScale = 3f;
        private const float GravityShare = 0.3f;
        private const int MaxPuffs = 600;

        private ParticleSystem _particles;

        public void Construct(Material material)
        {
            if (_particles != null)
            {
                throw new InvalidOperationException($"{nameof(ImpactDust)} is already constructed.");
            }

            if (material == null)
            {
                throw new ArgumentNullException(nameof(material));
            }

            _particles = ParticleLook.Create("Impact Dust Particles", transform, material);
            ParticleSystem.MainModule main = _particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = LifetimeSeconds;
            main.startSpeed = StartSpeedMetresPerSecond;
            main.startSize = StartSizeMetres;
            main.gravityModifier = GravityShare;
            main.maxParticles = MaxPuffs;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = _particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = _particles.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.SizeOverLifetimeModule growth = _particles.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, EndSizeScale));
            ParticleSystem.ColorOverLifetimeModule fade = _particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        /// <summary>Throws up dust at <paramref name="groundPoint"/>.</summary>
        public void Burst(Vector3 groundPoint)
        {
            if (_particles == null)
            {
                return;
            }

            var emit = new ParticleSystem.EmitParams { position = groundPoint, applyShapeToPosition = true };
            _particles.Emit(emit, PuffsPerImpact);
        }
    }
}

using System;
using System.Collections.Generic;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Water
{
    /// <summary>The drops a splash throws up, and the fine spray hanging over it for a moment.</summary>
    public sealed class WaterSpray : MonoBehaviour
    {
        private const int MaxDrops = 1200;
        private const int MaxPuffs = 60;
        private const float SmallestDropMetres = 0.025f;
        private const float LargestDropMetres = 0.075f;
        private const float StretchPerSpeed = 0.035f;
        private const float PuffSeconds = 0.55f;
        private const int PuffsPerSplash = 3;
        private const float PuffSizePerRadius = 1.6f;
        private const float PuffSpeedShare = 0.28f;
        private const float PuffAlpha = 0.28f;
        private const float DropAlpha = 0.9f;

        private ParticleSystem _drops;
        private ParticleSystem _puffs;

        /// <param name="puff">A soft lit particle material.</param>
        public void Construct(Material puff)
        {
            if (puff == null)
            {
                throw new ArgumentNullException(nameof(puff));
            }

            _drops = Particles("Drops", puff, MaxDrops);
            ParticleSystem.MainModule falling = _drops.main;
            falling.gravityModifier = SprayPlan.GravityMetresPerSecondSquared / -Physics.gravity.y;
            var stretched = _drops.GetComponent<ParticleSystemRenderer>();
            stretched.renderMode = ParticleSystemRenderMode.Stretch;
            stretched.velocityScale = StretchPerSpeed;
            stretched.lengthScale = 1f;

            _puffs = Particles("Fine spray", puff, MaxPuffs);
            ParticleSystem.ColorOverLifetimeModule fade = _puffs.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        public void Throw(Vector3 point, SplashSettings splash, IReadOnlyList<SprayDroplet> spray)
        {
            foreach (SprayDroplet drop in spray)
            {
                float size = UnityEngine.Random.Range(SmallestDropMetres, LargestDropMetres);
                Emit(_drops, (point, drop.Velocity.ToUnity()), (size, drop.FallSeconds, DropAlpha));
            }

            if (spray.Count == 0)
            {
                return;
            }

            for (int index = 0; index < PuffsPerSplash; index++)
            {
                Vector3 up = (Vector3.up + (UnityEngine.Random.insideUnitSphere * 0.4f)) * (splash.SpraySpeedMetresPerSecond * PuffSpeedShare);
                Emit(_puffs, (point, up), (splash.RadiusMetres * PuffSizePerRadius, PuffSeconds, PuffAlpha));
            }
        }

        private static void Emit(ParticleSystem particles, (Vector3 Place, Vector3 Velocity) start, (float Size, float Seconds, float Alpha) look)
        {
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = start.Place, velocity = start.Velocity, startSize = look.Size, startLifetime = look.Seconds,
                startColor = new Color(1f, 1f, 1f, look.Alpha)
            }, 1);
        }

        private ParticleSystem Particles(string name, Material material, int max)
        {
            ParticleSystem particles = ParticleLook.Create(name, transform, material);
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            return particles;
        }
    }
}

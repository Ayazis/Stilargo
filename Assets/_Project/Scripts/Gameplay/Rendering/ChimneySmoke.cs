using System;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// A thin plume of smoke rising and drifting from the chimney of each planned house, or from the top of its roof
    /// when its model has no chimney.
    /// </summary>
    public sealed class ChimneySmoke
    {
        private const float RoofSearchHalfSizeMetres = 3f;
        private const float FallbackRoofHeightMetres = 9f;
        private const float AboveRoofMetres = 1f;
        private const float AbovePotMetres = 0.1f;
        private const float LifetimeSeconds = 9f;
        private const float RiseMetresPerSecond = 1.2f;
        private const float StartSizeMetres = 0.5f;
        private const float EndSizeScale = 3f;
        private const float PuffsPerSecond = 2f;
        private const float DriftMetresPerSecond = 0.6f;
        private const float StartAlpha = 0.35f;
        private const int MaxPuffs = 40;

        private readonly Material _material;
        private readonly Transform _parent;

        public ChimneySmoke(Material material, Transform parent)
        {
            _material = material != null ? material : throw new ArgumentNullException(nameof(material));
            _parent = parent != null ? parent : throw new ArgumentNullException(nameof(parent));
        }

        public void Place(StreetDetailPlan plan, RoofHeights roofs, ChimneyIndex chimneys)
        {
            foreach (StreetDetailSpot spot in plan.ChimneySmoke)
            {
                if (chimneys.TryTopAt(spot.X, spot.Z, out System.Numerics.Vector3 pot))
                {
                    Plume(new Vector3(pot.X, pot.Y + AbovePotMetres, pot.Z));
                    continue;
                }

                float roof = roofs.HighestUnder(new WorldPoint(spot.X, spot.Z), RoofSearchHalfSizeMetres, FallbackRoofHeightMetres);
                Plume(new Vector3(spot.X, roof + AboveRoofMetres, spot.Z));
            }
        }

        private void Plume(Vector3 position)
        {
            ParticleSystem particles = ParticleLook.Create("Chimney Smoke", _parent, _material);
            particles.transform.position = position;
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = LifetimeSeconds;
            main.startSpeed = RiseMetresPerSecond;
            main.startSize = StartSizeMetres;
            main.startColor = new Color(1f, 1f, 1f, StartAlpha);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = MaxPuffs;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = PuffsPerSecond;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 5f;
            shape.radius = 0.15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.VelocityOverLifetimeModule drift = particles.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = DriftMetresPerSecond;
            drift.y = 0f;
            drift.z = DriftMetresPerSecond * 0.5f;

            ParticleSystem.SizeOverLifetimeModule growth = particles.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, EndSizeScale));

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            particles.Play();
        }
    }
}

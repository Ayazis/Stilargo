using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Moths that circle the lamps nearest to where the camera looks; further off they would be smaller than a pixel.</summary>
    public sealed class LampMoths : MonoBehaviour
    {
        private const int LampsWithMoths = 8;
        private const float CheckSeconds = 0.5f;
        private const float ReachMetres = 0.55f;
        private const float SizeMetres = 0.045f;
        private const float LifetimeSeconds = 6f;
        private const float TurnsPerSecond = 2.6f;

        private readonly List<Transform> _swarms = new List<Transform>();
        private IReadOnlyList<Vector3> _lamps;
        private Camera _camera;
        private float _nextCheck;

        public void Construct(Camera view, IReadOnlyList<Vector3> lamps, (int PerLamp, Material Look) moths)
        {
            _camera = view != null ? view : throw new ArgumentNullException(nameof(view));
            _lamps = lamps ?? throw new ArgumentNullException(nameof(lamps));
            Mesh shape = SmallShapes.Leaf();
            for (int index = 0; index < Mathf.Min(LampsWithMoths, lamps.Count) && moths.PerLamp > 0; index++)
            {
                _swarms.Add(CreateSwarm(moths, shape));
            }
        }

        private Transform CreateSwarm((int PerLamp, Material Look) moths, Mesh shape)
        {
            var holder = new GameObject("Moths");
            holder.transform.SetParent(transform, false);
            ParticleSystem swarm = holder.AddComponent<ParticleSystem>();
            swarm.Stop();
            ParticleSystem.MainModule main = swarm.main;
            main.startLifetime = LifetimeSeconds;
            main.startSpeed = 0f;
            main.startSize = SizeMetres;
            main.maxParticles = moths.PerLamp;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.prewarm = true;
            ParticleSystem.EmissionModule emission = swarm.emission;
            emission.rateOverTime = moths.PerLamp / LifetimeSeconds;
            ParticleSystem.ShapeModule area = swarm.shape;
            area.shapeType = ParticleSystemShapeType.Sphere;
            area.radius = ReachMetres;
            ParticleSystem.VelocityOverLifetimeModule circling = swarm.velocityOverLifetime;
            circling.orbitalY = new ParticleSystem.MinMaxCurve(-TurnsPerSecond, TurnsPerSecond);
            circling.orbitalX = new ParticleSystem.MinMaxCurve(-TurnsPerSecond * 0.4f, TurnsPerSecond * 0.4f);
            // No turn about this axis, but Unity wants all three as a range or it logs an error every frame.
            circling.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            circling.enabled = true;
            ParticleSystem.NoiseModule jitter = swarm.noise;
            jitter.enabled = true;
            jitter.strength = 0.8f;
            jitter.frequency = 1.6f;
            var look = holder.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = shape;
            look.sharedMaterial = moths.Look;
            look.enableGPUInstancing = false;
            look.shadowCastingMode = ShadowCastingMode.Off;
            swarm.Play();
            return holder.transform;
        }

        private void Update()
        {
            if (Time.time < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.time + CheckSeconds;
            Vector3 middle = GroundView.MiddleOf(_camera);
            List<Vector3> nearest = _lamps.OrderBy(lamp => (lamp - middle).sqrMagnitude).Take(_swarms.Count).ToList();

            // A swarm whose lamp is still near stays there; only the others move.
            var free = new Queue<Transform>(_swarms.Where(swarm => !nearest.Contains(swarm.position)));
            foreach (Vector3 lamp in nearest.Where(lamp => _swarms.All(swarm => swarm.position != lamp)).ToList())
            {
                free.Dequeue().position = lamp;
            }
        }
    }
}

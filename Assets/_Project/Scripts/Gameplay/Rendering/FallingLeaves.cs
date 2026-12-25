using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Lets single leaves drift down round whatever the camera looks at.</summary>
    public sealed class FallingLeaves : MonoBehaviour
    {
        private const float FromHeightMetres = 9f;
        private const float LifetimeSeconds = 11f;
        private const float FallMetresPerSecond = 0.85f;
        private const float WindMetresPerSecond = 0.9f;
        private const float SmallestMetres = 0.09f;
        private const float LargestMetres = 0.17f;
        private const float FullTurn = Mathf.PI * 2f;
        private const float FlutterMetresPerSecond = 0.7f;

        private Camera _camera;

        public void Construct(Camera view, AirLifeSettings settings, Material leaf)
        {
            _camera = view != null ? view : throw new ArgumentNullException(nameof(view));
            ParticleSystem leaves = gameObject.AddComponent<ParticleSystem>();
            leaves.Stop();
            ParticleSystem.MainModule main = leaves.main;
            main.startLifetime = LifetimeSeconds;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(SmallestMetres, LargestMetres);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, FullTurn);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, FullTurn);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, FullTurn);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.CeilToInt(settings.LeavesPerSecond * LifetimeSeconds);
            main.prewarm = true;
            ParticleSystem.EmissionModule emission = leaves.emission;
            emission.rateOverTime = settings.LeavesPerSecond;
            ParticleSystem.ShapeModule shape = leaves.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(settings.LeafAreaMetres, 1f, settings.LeafAreaMetres);
            ParticleSystem.VelocityOverLifetimeModule fall = leaves.velocityOverLifetime;
            fall.enabled = true;
            fall.space = ParticleSystemSimulationSpace.World;
            fall.x = WindMetresPerSecond;
            fall.y = -FallMetresPerSecond;
            fall.z = WindMetresPerSecond * 0.4f;
            ParticleSystem.NoiseModule flutter = leaves.noise;
            flutter.enabled = true;
            flutter.strength = FlutterMetresPerSecond;
            flutter.frequency = 0.35f;
            ParticleSystem.RotationOverLifetimeModule turn = leaves.rotationOverLifetime;
            turn.enabled = true;
            turn.separateAxes = true;
            turn.x = new ParticleSystem.MinMaxCurve(-2f, 2f);
            turn.y = new ParticleSystem.MinMaxCurve(-1f, 1f);
            turn.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            var look = GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = SmallShapes.Leaf();
            look.sharedMaterial = leaf;
            look.enableGPUInstancing = false;
            look.shadowCastingMode = ShadowCastingMode.Off;
            Follow();
            leaves.Play();
        }

        private void LateUpdate()
        {
            Follow();
        }

        private void Follow()
        {
            transform.position = GroundView.MiddleOf(_camera) + (Vector3.up * FromHeightMetres);
        }
    }
}

using System;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>One soldier's light in a dark house: the faint glow over them and, once they have a flashlight, its beam.</summary>
    internal sealed class SoldierLight : IDisposable
    {
        private const float GlowHeightMetres = 2.6f;
        private const int GlowShadowPixels = 256;

        // The beam starts beside the body instead of in the swinging hand, so walking doesn't shake the whole room.
        private const float BeamAheadMetres = 0.3f;
        private const float BeamLeftMetres = 0.15f;
        private const float MinBeamHeightMetres = 0.35f;
        private const float MaxBeamHeightMetres = 1.5f;
        private const float BeamHeightMetresPerSecond = 1.5f;

        // Skips the hand and the gun in front of the beam's start.
        private const float HeldShadowStartMetres = 0.35f;
        private const float PeekShadowStartMetres = 0.05f;

        private readonly GameObject _holder;
        private readonly Light _glow;
        private readonly FlashlightModels _models;
        private Light _beam;
        private FlashlightModel _flashlight;
        private FlashlightGrip _grip;
        private float _beamHeight = 1f;

        public SoldierLight(CombatUnit unit, Transform parent, FlashlightModels models)
        {
            Unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _holder = new GameObject("Soldier light");
            _holder.transform.SetParent(parent, false);
            _glow = PointLamp.Create("Glow", _holder.transform, Vector3.zero);
            PointLamp.CastShadows(_glow, GlowShadowPixels, ShadowUpdateMode.EveryFrame);
        }

        public CombatUnit Unit { get; }

        public void GoOut()
        {
            _holder.SetActive(false);
        }

        /// <param name="peek">What the soldier sees past a door; null while not peeking.</param>
        public void Shine(FlashlightLight light, float floorHeightMetres, PeekView peek)
        {
            _holder.SetActive(true);
            Vector3 feet = Unit.transform.position;
            feet.y = floorHeightMetres;
            _glow.transform.position = feet + (Vector3.up * GlowHeightMetres);
            PointLamp.Set(_glow, light.SoldierGlow);
            if (Unit.Combat.Gear == null || !Unit.Combat.Gear.HasFlashlight)
            {
                return;
            }

            TakeInHand();
            Quaternion aim = Tilted(Unit.transform.forward, light);
            _grip.Hold(_flashlight, aim);
            bool isOn = Unit.Combat.Gear.IsLightOn;
            _flashlight.LightLens(isOn ? light.LensNits : 0f);
            if (!isOn)
            {
                _beam.enabled = false;
                return;
            }

            if (peek == null)
            {
                SpotLamp.Set(_beam, light.Beam);
                SpotLamp.StartShadowsAt(_beam, HeldShadowStartMetres);
                _beam.transform.SetPositionAndRotation(HeldBeamStart(feet), aim);
                return;
            }

            ShineThrough(peek, light);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_holder);
        }

        private static Quaternion Tilted(Vector3 ahead, FlashlightLight light)
        {
            return Quaternion.LookRotation(Vector3.ProjectOnPlane(ahead, Vector3.up)) * Quaternion.Euler(light.TiltDownDegrees, 0f, 0f);
        }

        private void TakeInHand()
        {
            if (_flashlight != null)
            {
                return;
            }

            _flashlight = _models.Create(_holder.transform);
            _grip = new FlashlightGrip(Unit);
            _beam = SpotLamp.Create("Beam", _holder.transform);
        }

        private Vector3 HeldBeamStart(Vector3 feet)
        {
            float height = Mathf.Clamp(_flashlight.BeamStart.y - feet.y, MinBeamHeightMetres, MaxBeamHeightMetres);
            _beamHeight = Mathf.MoveTowards(_beamHeight, height, BeamHeightMetresPerSecond * Time.deltaTime);
            Transform body = Unit.transform;
            return feet + (Vector3.up * _beamHeight) + (body.forward * BeamAheadMetres) - (body.right * BeamLeftMetres);
        }

        // As wide as what the peek shows, from the same point just past the door.
        private void ShineThrough(PeekView peek, FlashlightLight light)
        {
            SpotLamp.Set(_beam, light.Beam.WithCone(Mathf.Min(peek.ViewAngleDegrees, SpotBeam.MaxConeDegrees)));
            SpotLamp.StartShadowsAt(_beam, PeekShadowStartMetres);
            var eye = new Vector3(peek.Position.X, peek.EyeHeightMetres, peek.Position.Z);
            _beam.transform.SetPositionAndRotation(eye, Tilted(new Vector3(peek.Facing.X, 0f, peek.Facing.Y), light));
        }
    }
}

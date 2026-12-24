using System;
using Stilargo.Core.Rendering;
using Stilargo.Core.Scenarios;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>Shows a <see cref="FloorFlashlight"/> lying there and shining along the floor, until somebody takes it.</summary>
    public sealed class FloorFlashlightView : MonoBehaviour
    {
        private const float ShadowStartMetres = 0.05f;

        private LightingOptions _lighting;
        private WalkableHouses _houses;
        private FlashlightModel _model;
        private Light _beam;

        public FloorFlashlight Flashlight { get; private set; }

        /// <summary>What the pointer can hover.</summary>
        public GameObject Look => _model.Look;

        public void Construct(FloorFlashlight flashlight, LightingOptions lighting, WalkableHouses houses)
        {
            Flashlight = flashlight ?? throw new ArgumentNullException(nameof(flashlight));
            _lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
            Flashlight.Taken += Vanish;
        }

        /// <param name="aim">The point on the floor it shines towards.</param>
        public void Lay(FlashlightModels models, Vector3 aim)
        {
            _model = (models ?? throw new ArgumentNullException(nameof(models))).Create(transform);
            Vector3 spot = Flashlight.Position.ToUnity();
            Vector3 ahead = Vector3.ProjectOnPlane(aim - spot, Vector3.up);
            Quaternion rotation = ahead == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(ahead);
            _model.Place(spot + (Vector3.up * FlashlightModel.RadiusMetres), rotation);
            _beam = SpotLamp.Create("Beam", transform);
            _beam.transform.SetPositionAndRotation(_model.BeamStart, rotation);
            SpotLamp.StartShadowsAt(_beam, ShadowStartMetres);
        }

        private void LateUpdate()
        {
            if (_beam == null)
            {
                return;
            }

            bool isInView = _houses.IsOnViewedFloor(Flashlight.Position.ToUnity());
            _model.Look.SetActive(isInView);
            EveningLight evening = _lighting.Current.Evening;
            _beam.enabled = evening != null && isInView;
            _model.LightLens(evening == null ? 0f : evening.Flashlight.LensNits);
            if (_beam.enabled)
            {
                SpotLamp.Set(_beam, evening.Flashlight.Beam);
            }
        }

        private void OnDestroy()
        {
            if (Flashlight != null)
            {
                Flashlight.Taken -= Vanish;
            }
        }

        private void Vanish()
        {
            gameObject.SetActive(false);
        }
    }
}

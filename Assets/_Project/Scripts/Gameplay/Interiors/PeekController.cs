using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Input;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Gameplay.CameraControl;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The peek key at doors, windows and corners. While a soldier peeks, the camera hangs over the place looking down
    /// at the kneeling soldier, and the camera controls move, tilt and swivel the peek instead of the free camera.
    /// </summary>
    public sealed class PeekController : MonoBehaviour
    {
        private IPlayerInput _input;
        private RtsCameraRig _cameraRig;
        private PeekMenu _peeks;
        private PeekSteering _steering;
        private HouseInteractions _interactions;
        private bool _isCameraHeld;

        public void Construct(IPlayerInput input, RtsCameraRig cameraRig, PeekMenu peeks)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _cameraRig = cameraRig != null ? cameraRig : throw new ArgumentNullException(nameof(cameraRig));
            _peeks = peeks ?? throw new ArgumentNullException(nameof(peeks));
            _steering = new PeekSteering(_peeks.Settings);
        }

        /// <summary>A place under the pointer goes before the nearest one.</summary>
        public void UsePointer(HouseInteractions interactions)
        {
            _interactions = interactions ?? throw new ArgumentNullException(nameof(interactions));
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }

            if (_input.WasPeekPressedThisFrame)
            {
                _peeks.Toggle(PointedPlace());
            }

            _peeks.Tick(_steering.Read(_input, _cameraRig.OrbitSettings, Time.deltaTime));
            _cameraRig.HoldMoveSeconds = _peeks.Settings.PeekCameraMoveSeconds;
            _cameraRig.IsKeyboardPanOn = !_peeks.IsPeeking;
            HoldCameraOverPlace();
        }

        private void OnDisable()
        {
            ReleaseCamera();
        }

        // Up the screen is the way the soldier looks, so they sit at the bottom of the view with the place above.
        private void HoldCameraOverPlace()
        {
            PeekView view = _peeks.View;
            if (view == null)
            {
                ReleaseCamera();
                return;
            }

            DoorSettings settings = _peeks.Settings;
            System.Numerics.Vector3 place = _peeks.Place.Centre;
            float yaw = (Mathf.Atan2(view.Straight.X, view.Straight.Y) * Mathf.Rad2Deg) + view.CameraSwivelDegrees;
            var lean = new Vector3(view.CameraOffset.X, 0f, view.CameraOffset.Y);
            _cameraRig.Hold(place.ToUnity() + lean, place.Y + settings.PeekCameraHeightMetres, view.CameraPitchDegrees, yaw);
            _isCameraHeld = true;
        }

        private void ReleaseCamera()
        {
            if (_isCameraHeld)
            {
                _cameraRig.Release();
                _isCameraHeld = false;
            }
        }

        private IPeekPlace PointedPlace()
        {
            return _interactions?.Hovered?.Interaction is IPeekable pointed ? pointed.PeekPlace : null;
        }
    }
}

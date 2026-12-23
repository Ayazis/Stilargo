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
    /// The peek key at the start house's doors. While a soldier peeks, the camera hangs over the door looking down
    /// at the kneeling soldier, and the camera controls move, tilt and swivel the peek instead of the free camera.
    /// </summary>
    public sealed class PeekController : MonoBehaviour
    {
        private IPlayerInput _input;
        private RtsCameraRig _cameraRig;
        private DoorMenu _doors;
        private PeekSteering _steering;
        private HouseInteractions _interactions;
        private bool _isCameraHeld;

        public void Construct(IPlayerInput input, RtsCameraRig cameraRig, DoorMenu doors)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _cameraRig = cameraRig != null ? cameraRig : throw new ArgumentNullException(nameof(cameraRig));
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _steering = new PeekSteering(_doors.Doors.Settings);
        }

        /// <summary>A door under the pointer goes before the nearest one.</summary>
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
                _doors.TogglePeek(PointedDoor());
            }

            _doors.TickPeek(_steering.Read(_input, _cameraRig.OrbitSettings, Time.deltaTime));
            _cameraRig.HoldMoveSeconds = _doors.Doors.Settings.PeekCameraMoveSeconds;
            _cameraRig.IsKeyboardPanOn = !_doors.IsPeeking;
            HoldCameraOverDoor();
        }

        private void OnDisable()
        {
            ReleaseCamera();
        }

        // Up the screen is through the door, so the soldier sits at the bottom of the view with the door above.
        private void HoldCameraOverDoor()
        {
            PeekView view = _doors.PeekView;
            if (view == null)
            {
                ReleaseCamera();
                return;
            }

            DoorSettings settings = _doors.Doors.Settings;
            System.Numerics.Vector3 door = _doors.PeekedDoor.Spot.Centre;
            float yaw = (Mathf.Atan2(view.Straight.X, view.Straight.Y) * Mathf.Rad2Deg) + view.CameraSwivelDegrees;
            var lean = new Vector3(view.CameraOffset.X, 0f, view.CameraOffset.Y);
            _cameraRig.Hold(door.ToUnity() + lean, door.Y + settings.PeekCameraHeightMetres, view.CameraPitchDegrees, yaw);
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

        private Door PointedDoor()
        {
            return _interactions?.Hovered?.Interaction is DoorInteraction pointed ? pointed.Door : null;
        }
    }
}

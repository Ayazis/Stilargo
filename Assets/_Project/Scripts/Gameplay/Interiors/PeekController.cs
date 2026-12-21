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
    /// at the kneeling soldier, and the pan keys turn the view, relative to the screen, instead of moving the camera.
    /// </summary>
    public sealed class PeekController : MonoBehaviour
    {
        private IPlayerInput _input;
        private RtsCameraRig _cameraRig;
        private DoorMenu _doors;
        private HouseInteractions _interactions;
        private bool _isCameraHeld;

        public void Construct(IPlayerInput input, RtsCameraRig cameraRig, DoorMenu doors)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _cameraRig = cameraRig != null ? cameraRig : throw new ArgumentNullException(nameof(cameraRig));
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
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

            _doors.TickPeek(SteerDirection(), Time.deltaTime);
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
            float yaw = Mathf.Atan2(view.Straight.X, view.Straight.Y) * Mathf.Rad2Deg;
            _cameraRig.Hold(door.ToUnity(), door.Y + settings.PeekCameraHeightMetres, settings.PeekCameraPitchDegrees, yaw);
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

        // The keys follow the held camera, which looks through the door, not the camera the player had before.
        private System.Numerics.Vector2 SteerDirection()
        {
            PeekView view = _doors.PeekView;
            return view == null ? System.Numerics.Vector2.Zero : view.GroundDirectionOf(_input.PanAxis);
        }
    }
}

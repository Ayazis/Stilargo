using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Input;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Gameplay.CameraControl;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The peek key at the start house's doors. While a soldier peeks, the pan keys turn the view, relative to the
    /// screen, instead of moving the camera.
    /// </summary>
    public sealed class PeekController : MonoBehaviour
    {
        private IPlayerInput _input;
        private RtsCameraRig _cameraRig;
        private DoorMenu _doors;
        private HouseInteractions _interactions;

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
            _cameraRig.IsKeyboardPanOn = !_doors.IsPeeking;
        }

        private Door PointedDoor()
        {
            return _interactions?.Hovered?.Interaction is DoorInteraction pointed ? pointed.Door : null;
        }

        private System.Numerics.Vector2 SteerDirection()
        {
            System.Numerics.Vector2 keys = _input.PanAxis;
            Vector3 ground = _cameraRig.FlatFacing * new Vector3(keys.X, 0f, keys.Y);
            return new System.Numerics.Vector2(ground.x, ground.z);
        }
    }
}

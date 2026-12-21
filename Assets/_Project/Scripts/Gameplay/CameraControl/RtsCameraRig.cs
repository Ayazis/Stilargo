using System;
using Stilargo.Core.Camera;
using Stilargo.Core.Input;
using UnityEngine;

namespace Stilargo.Gameplay.CameraControl
{
    /// <summary>
    /// Drives the transform it sits on (the camera) from the Core RTS camera rules: pan and zoom from
    /// <see cref="RtsCameraMotion"/>, turn and tilt from <see cref="CameraOrbit"/>.
    /// Does nothing until the composition root calls <see cref="Construct"/>.
    /// </summary>
    public sealed class RtsCameraRig : MonoBehaviour
    {
        private const float GroundHeight = 0f;

        private IPlayerInput _input;
        private RtsCameraMotion _motion;
        private CameraOrbit _orbit;
        private CameraState _state;
        private CameraAngles _angles;

        private bool IsConstructed => _motion != null;

        /// <summary>The ground point the camera looks at: the centre of the screen.</summary>
        public Vector3 FocusPoint => _state.Focus.ToWorldPosition(GroundHeight);

        /// <summary>Which way the view faces, turned about the vertical only, without the downward tilt.</summary>
        public Quaternion FlatFacing => Quaternion.Euler(0f, _angles.YawDegrees, 0f);

        /// <summary>Switched off while the pan keys steer something else, such as a peek past a door.</summary>
        public bool IsKeyboardPanOn
        {
            get => IsConstructed && _motion.IsKeyboardPanOn;
            set
            {
                if (!IsConstructed)
                {
                    throw new InvalidOperationException($"{nameof(RtsCameraRig)} must be constructed before its pan keys can be switched.");
                }

                _motion.IsKeyboardPanOn = value;
            }
        }

        public void Construct(IPlayerInput input, CameraSettings settings, CameraLimits limits)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _input = input;
            _motion = new RtsCameraMotion(settings.ToMotionSettings(limits));
            _orbit = new CameraOrbit(settings.ToOrbitSettings(limits));
            _angles = _orbit.Constrain(new CameraAngles(transform.eulerAngles.y, settings.PitchDegrees));

            // Start from wherever the camera was placed in the scene, pulled inside the map.
            _state = _motion.Constrain(StateFromTransform());
            ApplyPose();
        }

        /// <summary>Moves the camera so it looks at <paramref name="groundPoint"/>, keeping its height and angles.</summary>
        public void FocusOn(Vector3 groundPoint)
        {
            FocusOn(groundPoint, _state.Height);
        }

        /// <summary>Looks at <paramref name="groundPoint"/> from <paramref name="heightMetres"/> up, keeping the angles.</summary>
        public void FocusOn(Vector3 groundPoint, float heightMetres)
        {
            if (!IsConstructed)
            {
                throw new InvalidOperationException($"{nameof(RtsCameraRig)} must be constructed before it can focus.");
            }

            _state = _motion.Constrain(new CameraState(groundPoint.ToGroundPlane(), heightMetres, _angles.YawDegrees));
            ApplyPose();
        }

        private void LateUpdate()
        {
            if (!IsConstructed)
            {
                return;
            }

            // Unscaled time so the camera still moves while the game is paused or slowed.
            CameraFrame frame = CameraFrame.Capped(new ScreenSize(Screen.width, Screen.height), Time.unscaledDeltaTime);
            float oldPitch = _angles.PitchDegrees;
            _angles = _orbit.Step(_angles, _input, frame.DeltaTime);
            float height = TiltDistance.HeightAfterTilt(_state.Height, oldPitch, _angles.PitchDegrees);
            var turned = new CameraState(_state.Focus, height, _angles.YawDegrees);
            _state = _motion.Step(turned, _input, frame);
            ApplyPose();
        }

        private CameraState StateFromTransform()
        {
            Vector3 position = transform.position;
            Vector3 focus = position + (FlatForward() * HorizontalOffset(position.y));
            return new CameraState(focus.ToGroundPlane(), position.y, _angles.YawDegrees);
        }

        private void ApplyPose()
        {
            // The camera sits behind the focus, against its facing, so that looking down at the pitch
            // the focus ends up in the centre of the screen.
            Vector3 position = FocusPoint - (FlatForward() * HorizontalOffset(_state.Height)) + (Vector3.up * _state.Height);
            transform.SetPositionAndRotation(position, Quaternion.Euler(_angles.PitchDegrees, _angles.YawDegrees, 0f));
        }

        private Vector3 FlatForward()
        {
            return FlatFacing * Vector3.forward;
        }

        /// <summary>Ground distance between the camera and its focus for a given height.</summary>
        private float HorizontalOffset(float height)
        {
            float pitchRadians = _angles.PitchDegrees * Mathf.Deg2Rad;

            // Cos over sin rather than 1 / tan, which blows up to a huge negative number at 90 degrees.
            return height * Mathf.Cos(pitchRadians) / Mathf.Sin(pitchRadians);
        }
    }
}

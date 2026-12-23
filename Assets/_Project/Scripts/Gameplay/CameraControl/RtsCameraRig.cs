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
        private OrbitSettings _orbitSettings;
        private CameraState _state;
        private CameraAngles _angles;
        private CameraHold? _hold;
        private bool _isMoving;
        private float _moveElapsedSeconds;
        private Vector3 _moveFromPosition;
        private Quaternion _moveFromRotation;

        private readonly struct CameraHold
        {
            public CameraHold(Vector3 focus, float heightMetres, float pitchDegrees, float yawDegrees)
            {
                Focus = focus;
                HeightMetres = heightMetres;
                PitchDegrees = pitchDegrees;
                YawDegrees = yawDegrees;
            }

            public Vector3 Focus { get; }
            public float HeightMetres { get; }
            public float PitchDegrees { get; }
            public float YawDegrees { get; }
        }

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

        /// <summary>The player's turn and tilt speeds, so that other camera controls feel the same.</summary>
        public OrbitSettings OrbitSettings => IsConstructed
            ? _orbitSettings
            : throw new InvalidOperationException($"{nameof(RtsCameraRig)} must be constructed before its turn speeds can be read.");

        /// <summary>How long the camera takes to fly into a held pose and back out of it; 0 jumps.</summary>
        public float HoldMoveSeconds { get; set; }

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
            _orbitSettings = settings.ToOrbitSettings(limits);
            _orbit = new CameraOrbit(_orbitSettings);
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

        /// <summary>
        /// Takes the camera over: it hangs <paramref name="heightMetres"/> above the world's ground over
        /// <paramref name="focus"/>, tilted and turned as given, and ignores the player's controls until <see cref="Release"/>.
        /// </summary>
        public void Hold(Vector3 focus, float heightMetres, float pitchDegrees, float yawDegrees)
        {
            if (!IsConstructed)
            {
                throw new InvalidOperationException($"{nameof(RtsCameraRig)} must be constructed before it can be held.");
            }

            if (!_hold.HasValue)
            {
                BeginMove();
            }

            _hold = new CameraHold(focus, heightMetres, pitchDegrees, yawDegrees);
        }

        /// <summary>Flies the camera back to where the player left it, then gives the controls back.</summary>
        public void Release()
        {
            if (!_hold.HasValue)
            {
                return;
            }

            _hold = null;
            BeginMove();
        }

        private void LateUpdate()
        {
            if (!IsConstructed)
            {
                return;
            }

            if (_hold.HasValue)
            {
                ApplyHold(_hold.Value);
                return;
            }

            if (_isMoving)
            {
                ApplyReturn();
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

        private void ApplyHold(CameraHold hold)
        {
            float pitchRadians = hold.PitchDegrees * Mathf.Deg2Rad;
            var facing = Quaternion.Euler(0f, hold.YawDegrees, 0f);
            float behind = hold.HeightMetres * Mathf.Cos(pitchRadians) / Mathf.Sin(pitchRadians);
            Vector3 target = hold.Focus - (facing * Vector3.forward * behind) + (Vector3.up * hold.HeightMetres);
            MoveTowards(target, Quaternion.Euler(hold.PitchDegrees, hold.YawDegrees, 0f));
        }

        private void ApplyReturn()
        {
            MoveTowards(FreePosition(), FreeRotation());
        }

        private void BeginMove()
        {
            _isMoving = true;
            _moveElapsedSeconds = 0f;
            _moveFromPosition = transform.position;
            _moveFromRotation = transform.rotation;
        }

        // Eased over a fixed time so every fly-in and fly-out looks alike; the target may still drift while it runs.
        private void MoveTowards(Vector3 position, Quaternion rotation)
        {
            if (!_isMoving)
            {
                transform.SetPositionAndRotation(position, rotation);
                return;
            }

            _moveElapsedSeconds += Time.unscaledDeltaTime;
            float progress = HoldMoveSeconds > 0f ? Mathf.Clamp01(_moveElapsedSeconds / HoldMoveSeconds) : 1f;
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            transform.SetPositionAndRotation(Vector3.Lerp(_moveFromPosition, position, eased), Quaternion.Slerp(_moveFromRotation, rotation, eased));
            _isMoving = progress < 1f;
        }

        private CameraState StateFromTransform()
        {
            Vector3 position = transform.position;
            Vector3 focus = position + (FlatForward() * HorizontalOffset(position.y));
            return new CameraState(focus.ToGroundPlane(), position.y, _angles.YawDegrees);
        }

        private void ApplyPose()
        {
            transform.SetPositionAndRotation(FreePosition(), FreeRotation());
        }

        // The camera sits behind the focus, against its facing, so that looking down at the pitch
        // the focus ends up in the centre of the screen.
        private Vector3 FreePosition()
        {
            return FocusPoint - (FlatForward() * HorizontalOffset(_state.Height)) + (Vector3.up * _state.Height);
        }

        private Quaternion FreeRotation()
        {
            return Quaternion.Euler(_angles.PitchDegrees, _angles.YawDegrees, 0f);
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

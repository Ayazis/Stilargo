using System;
using System.Numerics;
using Stilargo.Core.Fog;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// What a soldier sees past a door, a window or a corner: a wide cone from just behind it that can be turned to
    /// either side. Only the peeking side gains sight; a shut door still blocks everyone else. The camera over it leans to the side the view is turned to, and can be tilted and swivelled around it.
    /// </summary>
    public sealed class PeekView : IVisionSource
    {
        private const float FullTurnDegrees = 360f;
        private const float DegreesToRadians = MathF.PI / 180f;

        private readonly DoorSettings _settings;
        private readonly Vector2 _straight;
        private readonly Vector2 _right;
        private readonly float _halfAngleCosine;

        public PeekView(IPeekPlace place, Vector3 peekerPosition, DoorSettings settings)
        {
            if (place == null)
            {
                throw new ArgumentNullException(nameof(place));
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Vector3 ahead = place.AheadFrom(peekerPosition);
            _straight = new Vector2(ahead.X, ahead.Z);
            _right = new Vector2(_straight.Y, -_straight.X);
            CameraPitchDegrees = settings.PeekCameraPitchDegrees;
            _halfAngleCosine = MathF.Cos(settings.PeekViewAngleDegrees / 2f * DegreesToRadians);
            Vector3 eye = place.Centre + (ahead * place.EyeAheadMetres);
            EyeHeightMetres = eye.Y + VisionSettings.DefaultEyeHeightMetres;
            Position = new WorldPoint(eye.X, EyeHeightMetres, eye.Z);
        }

        public WorldPoint Position { get; }

        /// <summary>Straight through the door on the ground (world X and Z), the way the peeker looks before any turning.</summary>
        public Vector2 Straight => _straight;

        public float VisionRadius => _settings.PeekRangeMetres;

        public float EyeHeightMetres { get; }

        /// <summary>How wide the view is, from one side to the other.</summary>
        public float ViewAngleDegrees => _settings.PeekViewAngleDegrees;

        /// <summary>How far the view is turned from straight through the door: positive to the peeker's right, negative to the left.</summary>
        public float TurnDegrees { get; private set; }

        /// <summary>Where the middle of the view points on the ground (world X and Z).</summary>
        public Vector2 Facing
        {
            get
            {
                float turn = TurnDegrees * DegreesToRadians;
                return (_straight * MathF.Cos(turn)) + (_right * MathF.Sin(turn));
            }
        }

        /// <summary>The camera's tilt, in degrees down from the horizon.</summary>
        public float CameraPitchDegrees { get; private set; }

        /// <summary>How far the camera has been turned around the door from looking straight through it, clockwise seen from above.</summary>
        public float CameraSwivelDegrees { get; private set; }

        /// <summary>How far the camera has moved sideways from over the door, on the ground (world X and Z).</summary>
        public Vector2 CameraOffset
        {
            get
            {
                float max = _settings.PeekMaxTurnDegrees;
                return max > 0f ? _right * (TurnDegrees / max * _settings.PeekCameraSlideMetres) : Vector2.Zero;
            }
        }

        public bool Covers(WorldPoint point)
        {
            var towards = new Vector2(point.X - Position.X, point.Z - Position.Z);
            return Vector2.Dot(towards, Facing) >= _halfAngleCosine * towards.Length();
        }

        /// <summary>
        /// Moves the view and camera, the view and tilt no further than the scope and the camera allow. The camera
        /// swivels all the way round; once it looks back at the peeker, left and right swap to stay as on screen.
        /// </summary>
        public void Look(PeekLook look)
        {
            CameraSwivelDegrees = (CameraSwivelDegrees + look.SwivelDegrees) % FullTurnDegrees;
            float screenSide = MathF.Cos(CameraSwivelDegrees * DegreesToRadians) < 0f ? -1f : 1f;
            float maxTurn = _settings.PeekMaxTurnDegrees;
            TurnDegrees = Math.Clamp(TurnDegrees + (look.TurnDegrees * screenSide), -maxTurn, maxTurn);
            CameraPitchDegrees = Math.Clamp(
                CameraPitchDegrees - look.TiltUpDegrees, _settings.PeekCameraMinPitchDegrees, _settings.PeekCameraMaxPitchDegrees);
        }
    }
}

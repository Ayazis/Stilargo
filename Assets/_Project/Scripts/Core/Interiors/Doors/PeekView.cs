using System;
using System.Numerics;
using Stilargo.Core.Fog;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// What a soldier sees past a shut door, as if through a scope pushed under it: a wide cone from just behind the
    /// door that can be turned to either side. Only the peeking side gains sight; the door still blocks everyone else.
    /// </summary>
    public sealed class PeekView : IVisionSource
    {
        // Past the door's own line, which would otherwise block the view.
        private const float EyePastDoorMetres = 0.15f;

        // Pointing back at the soldier means neither left nor right, so the view stays where it is.
        private const float BackwardsDegrees = 135f;

        private const float DegreesToRadians = MathF.PI / 180f;

        private readonly DoorSettings _settings;
        private readonly Vector2 _straight;
        private readonly Vector2 _side;
        private readonly float _halfAngleCosine;

        public PeekView(Door door, Vector3 peekerPosition, DoorSettings settings)
        {
            if (door == null)
            {
                throw new ArgumentNullException(nameof(door));
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Vector3 ahead = door.Spot.Across * -door.Spot.SideOf(peekerPosition);
            _straight = new Vector2(ahead.X, ahead.Z);
            _side = new Vector2(-_straight.Y, _straight.X);
            _halfAngleCosine = MathF.Cos(settings.PeekViewAngleDegrees / 2f * DegreesToRadians);
            Vector3 eye = door.Spot.Centre + (ahead * EyePastDoorMetres);
            EyeHeightMetres = eye.Y + VisionSettings.DefaultEyeHeightMetres;
            Position = new WorldPoint(eye.X, EyeHeightMetres, eye.Z);
        }

        public WorldPoint Position { get; }

        public float VisionRadius => _settings.PeekRangeMetres;

        public float EyeHeightMetres { get; }

        /// <summary>How far the view is turned away from straight through the door, to either side.</summary>
        public float TurnDegrees { get; private set; }

        /// <summary>Where the middle of the view points on the ground (world X and Z).</summary>
        public Vector2 Facing
        {
            get
            {
                float turn = TurnDegrees * DegreesToRadians;
                return (_straight * MathF.Cos(turn)) + (_side * MathF.Sin(turn));
            }
        }

        public bool Covers(WorldPoint point)
        {
            var towards = new Vector2(point.X - Position.X, point.Z - Position.Z);
            return Vector2.Dot(towards, Facing) >= _halfAngleCosine * towards.Length();
        }

        /// <summary>Turns the view towards a direction on the ground (world X and Z), no further than the scope allows.</summary>
        public void Steer(Vector2 groundDirection, float seconds)
        {
            if (groundDirection == Vector2.Zero)
            {
                return;
            }

            float wanted = MathF.Atan2(Vector2.Dot(groundDirection, _side), Vector2.Dot(groundDirection, _straight)) / DegreesToRadians;
            if (MathF.Abs(wanted) > BackwardsDegrees)
            {
                return;
            }

            float target = Math.Clamp(wanted, -_settings.PeekMaxTurnDegrees, _settings.PeekMaxTurnDegrees);
            float step = _settings.PeekTurnDegreesPerSecond * seconds;
            TurnDegrees += Math.Clamp(target - TurnDegrees, -step, step);
        }
    }
}

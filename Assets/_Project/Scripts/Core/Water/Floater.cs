using System;

namespace Stilargo.Core.Water
{
    /// <summary>
    /// Something that floats: the water pushes it towards its own height and slope, and it swings about them like a
    /// spring until the damping has taken the movement out.
    /// </summary>
    public sealed class Floater
    {
        private const float LongestStepSeconds = 1f / 60f;
        private const float FullTurn = 2f * MathF.PI;

        private readonly float _stiffness;
        private readonly float _drag;
        private float _heaveSpeed;
        private float _pitchSpeed;
        private float _rollSpeed;

        public Floater(float periodSeconds, float dampingShare)
        {
            if (!(periodSeconds > 0f) || float.IsInfinity(periodSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(periodSeconds), periodSeconds, "Must be a positive number.");
            }

            if (!(dampingShare >= 0f) || dampingShare > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(dampingShare), dampingShare, "Must be between 0 and 1.");
            }

            float swing = FullTurn / periodSeconds;
            _stiffness = swing * swing;
            _drag = 2f * dampingShare * swing;
        }

        public float HeaveMetres { get; private set; }

        public float PitchDegrees { get; private set; }

        public float RollDegrees { get; private set; }

        public void Tick(HullWater water, float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be zero or a positive number.");
            }

            for (float left = seconds; left > 0f; left -= LongestStepSeconds)
            {
                float step = MathF.Min(left, LongestStepSeconds);
                HeaveMetres = Swing(HeaveMetres, water.LevelMetres, ref _heaveSpeed, step);
                PitchDegrees = Swing(PitchDegrees, water.PitchDegrees, ref _pitchSpeed, step);
                RollDegrees = Swing(RollDegrees, water.RollDegrees, ref _rollSpeed, step);
            }
        }

        private float Swing(float value, float target, ref float speed, float seconds)
        {
            speed += (((target - value) * _stiffness) - (speed * _drag)) * seconds;
            return value + (speed * seconds);
        }
    }
}

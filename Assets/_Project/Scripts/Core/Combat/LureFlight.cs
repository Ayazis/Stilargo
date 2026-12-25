using System;
using System.Numerics;
using Stilargo.Core.Water;

namespace Stilargo.Core.Combat
{
    /// <summary>A committed throw spends its item at release. The flight then belongs to the world.</summary>
    public sealed class LureFlight
    {
        private const float Gravity = 9.81f;
        private const float MinimumSeconds = 0.48f;
        private const float HorizontalSpeed = 10f;
        private const float LoftSeconds = 0.16f;
        private readonly SurvivorGear _bottle;
        private IOpenWater _water;
        private Vector3 _start;
        private float _duration;
        private float _elapsed;

        public LureFlight(Vector3 target, SurvivorGear bottle)
        {
            Target = target;
            _bottle = bottle;
        }

        public event Action<LureFlight> Landed;
        public Vector3 Target { get; }
        public Vector3 Position { get; private set; }
        public bool IsBottle => _bottle != null;
        public bool IsReleased => _duration > 0f;
        public bool HasLanded { get; private set; }

        /// <summary>It fell into water instead of on something hard.</summary>
        public bool IsInWater => HasLanded && _water != null && _water.IsWaterAt(Position);

        public float Progress => IsReleased ? _elapsed / _duration : 0f;

        /// <summary>Lets it fall into the town's water.</summary>
        public LureFlight Over(IOpenWater water)
        {
            _water = water;
            return this;
        }

        public float NoiseRadius(StealthSettings settings)
        {
            return IsBottle ? _bottle.Settings.BottleNoise : settings.LureNoise;
        }

        public bool Release(Vector3 hand)
        {
            if (IsReleased || IsBottle && !_bottle.TryThrowBottle())
            {
                return false;
            }

            Position = _start = hand;
            Vector3 offset = Target - hand;
            float fall = MathF.Sqrt(2f * Math.Abs(offset.Y) / Gravity);
            float across = new Vector2(offset.X, offset.Z).Length() / HorizontalSpeed;
            _duration = Math.Max(MinimumSeconds, Math.Max(fall, across) + LoftSeconds);
            return true;
        }

        public void Advance(float seconds, Func<Vector3, Vector3, Vector3?> obstacle)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            if (!IsReleased || HasLanded || seconds == 0f)
            {
                return;
            }

            _elapsed = Math.Min(_duration, _elapsed + seconds);
            float lift = Gravity * _elapsed * (_duration - _elapsed) * 0.5f;
            Vector3 next = Vector3.Lerp(_start, Target, Progress) + Vector3.UnitY * lift;
            Vector3? hit = obstacle?.Invoke(Position, next);
            Position = hit ?? next;
            if (hit.HasValue || _elapsed >= _duration)
            {
                HasLanded = true;
                Landed?.Invoke(this);
            }
        }
    }
}

using System;
using System.Numerics;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>
    /// One climb over a window sill: up to the wall, onto the sill, a moment crouched on it, down on the other side and
    /// clear of the wall. The soldiers' climbing clip is made for these moments.
    /// </summary>
    public sealed class WindowClimb
    {
        /// <summary>The moments of a climb, as shares of its time.</summary>
        public const float AtWall = 0.2f;
        public const float OnSill = 0.45f;
        public const float OffSill = 0.58f;
        public const float Landed = 0.82f;

        // How much of the way across is walking up to the wall, and again walking away from it.
        private const float AtWallShare = 0.3f;

        private readonly Vector3 _from;
        private readonly Vector3 _to;
        private readonly float _sillMetres;
        private readonly float _seconds;
        private float _elapsed;

        public WindowClimb(Vector3 from, Vector3 to, float sillMetres, float seconds)
        {
            _from = from;
            _to = to;
            _sillMetres = sillMetres >= 0f ? sillMetres : throw new ArgumentOutOfRangeException(nameof(sillMetres), sillMetres, "Must be zero or positive.");
            _seconds = seconds > 0f ? seconds : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be positive.");
        }

        public bool IsDone => _elapsed >= _seconds;

        public Vector3 Direction => _to - _from;

        /// <summary>From 0 at the start to 1 on the other side.</summary>
        public float Progress => Math.Min(1f, _elapsed / _seconds);

        /// <summary>Where the feet are now; at sill height around halfway.</summary>
        public Vector3 Feet
        {
            get
            {
                float progress = Progress;
                float up = Eased(progress, AtWall, OnSill);
                float down = Eased(progress, OffSill, Landed);
                float across = (AtWallShare * Eased(progress, 0f, AtWall)) + ((0.5f - AtWallShare) * (up + down)) + (AtWallShare * Eased(progress, Landed, 1f));
                return Vector3.Lerp(_from, _to, across) + (Vector3.UnitY * (_sillMetres * (up - down)));
            }
        }

        private static float Eased(float progress, float start, float end)
        {
            float share = Math.Clamp((progress - start) / (end - start), 0f, 1f);
            return share * share * (3f - (2f * share));
        }

        public void Tick(float seconds)
        {
            _elapsed += seconds;
        }
    }
}

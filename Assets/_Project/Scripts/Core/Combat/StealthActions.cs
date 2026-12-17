using System;
using System.Numerics;

namespace Stilargo.Core.Combat
{
    /// <summary>Range, rear approach and the shared recovery time for a distraction order.</summary>
    public sealed class StealthActions
    {
        private readonly StealthSettings _settings;

        public StealthActions(StealthSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public float RemainingSeconds { get; private set; }

        public void Tick(float seconds)
        {
            if (!(seconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            RemainingSeconds = Math.Max(0f, RemainingSeconds - seconds);
        }

        public bool TryThrow(Vector3 from, Vector3 target)
        {
            if (RemainingSeconds > 0f || Vector3.Distance(from, target) > _settings.ThrowRange)
            {
                return false;
            }

            RemainingSeconds = _settings.LureCooldown;
            return true;
        }

        public bool CanReachFromBehind(Vector3 soldier, Vector3 mutant, Vector3 facing)
        {
            Vector3 offset = soldier - mutant;
            return offset.Length() <= _settings.KnockOutReach
                && offset.X * facing.X + offset.Z * facing.Z < 0f;
        }
    }
}

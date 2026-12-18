using System;

namespace Stilargo.Core.Combat
{
    /// <summary>Small impacts flinch. A heavy hit or a hit during a lunge costs the enemy its attack.</summary>
    public sealed class HitReaction : IImpairment
    {
        private const float HeavyFraction = 0.2f;
        private const float FlinchSeconds = 0.24f;
        public const float StaggerSeconds = 0.62f;
        private const float StaggerSpeed = 0.18f;
        private const float FlinchSpeed = 0.72f;
        private readonly float _recovery;
        private float _cooldown;
        private float _remaining;
        private float _duration;

        public HitReaction(float recovery)
        {
            _recovery = Math.Max(recovery, StaggerSeconds);
        }

        public bool IsActive => _remaining > 0f;
        public bool IsStaggered => IsActive && _duration == StaggerSeconds;
        public float Progress => IsActive ? 1f - _remaining / _duration : 0f;
        public float MoveSpeedMultiplier => IsStaggered ? StaggerSpeed : IsActive ? FlinchSpeed : 1f;
        public float HitChanceMultiplier => 1f;

        public void Receive(float fraction, UnitCombat combat)
        {
            if (_cooldown > 0f || !(fraction > 0f))
            {
                return;
            }

            _duration = fraction >= HeavyFraction || combat.IsWindingUp ? StaggerSeconds : FlinchSeconds;
            _remaining = _duration;
            _cooldown = _recovery;
            combat.Interrupt();
        }

        public void Tick(float seconds)
        {
            _cooldown = Math.Max(0f, _cooldown - seconds);
            _remaining = Math.Max(0f, _remaining - seconds);
        }
    }
}

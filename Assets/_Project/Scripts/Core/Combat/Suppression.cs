using System;
using System.Numerics;

namespace Stilargo.Core.Combat
{
    /// <summary>
    /// How pinned down a unit is by incoming fire, 0 to 1. Every shot at the unit raises it, hits more than misses;
    /// it fades over time. A suppressed unit aims and moves worse and remembers where the fire came from.
    /// </summary>
    public sealed class Suppression : IImpairment
    {
        private const float NoEffect = 1f;
        private const float Full = 1f;

        private readonly SuppressionSettings _settings;

        public Suppression(SuppressionSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public float Level { get; private set; }

        public bool IsSuppressed => Level > 0f && Level >= _settings.SuppressedAtLevel;

        /// <summary>True while the fire that caused the suppression is still remembered.</summary>
        public bool HasThreat { get; private set; }

        /// <summary>Where the latest shot came from; only meaningful while <see cref="HasThreat"/>.</summary>
        public Vector3 ThreatPosition { get; private set; }

        public float HitChanceMultiplier => NoEffect - (Level * _settings.MaxHitChancePenalty);

        public float MoveSpeedMultiplier => NoEffect - (Level * _settings.MaxMoveSpeedPenalty);

        public void TakeNearMiss(Vector3 shooterPosition)
        {
            Raise(_settings.LevelPerNearMiss, shooterPosition);
        }

        public void TakeHit(Vector3 shooterPosition)
        {
            Raise(_settings.LevelPerHit, shooterPosition);
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            Level = Math.Max(0f, Level - (_settings.DecayPerSecond * deltaSeconds));
            if (Level <= 0f)
            {
                HasThreat = false;
            }
        }

        private void Raise(float amount, Vector3 shooterPosition)
        {
            Level = Math.Min(Full, Level + amount);
            ThreatPosition = shooterPosition;
            HasThreat = true;
        }
    }
}

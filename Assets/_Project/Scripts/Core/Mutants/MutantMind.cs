using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// Suspicion belongs to the mutant. A sound only suggests a place to investigate.
    /// Confirmed sight gives combat control, until the target is lost behind cover.
    /// </summary>
    public sealed class MutantMind : ITargetFilter
    {
        private readonly MutantSettings _settings;
        private readonly PreySense _nearest;
        private readonly IReadOnlyList<ICombatTarget> _prey;
        private float _searchRemaining;

        public MutantMind(MutantSenses senses, MutantSettings settings, IReadOnlyList<ICombatTarget> prey)
        {
            Senses = senses ?? throw new ArgumentNullException(nameof(senses));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _prey = prey ?? throw new ArgumentNullException(nameof(prey));
            _nearest = new PreySense(prey);
        }

        public MutantSenses Senses { get; }
        public float Suspicion { get; private set; }
        public bool IsChasing { get; private set; }
        public bool IsSearching => !IsChasing && _searchRemaining > 0f;
        public bool IsUnaware => !IsChasing && !IsSearching && !Senses.IsAlert && !Senses.IsProvoked;
        public Vector3 SearchPoint { get; private set; }

        public MutantAlert Alert => IsChasing ? MutantAlert.Chasing : IsSearching ? MutantAlert.Investigating : MutantAlert.Calm;

        /// <summary>How much of its search time is left, 1 right after noticing something; the mutant loses interest at 0.</summary>
        public float InterestFraction => IsChasing ? 1f : Math.Clamp(_searchRemaining / _settings.SearchSeconds, 0f, 1f);

        /// <summary>Time since the mutant last saw prey; infinite until it first does.</summary>
        public float SecondsSinceSeen { get; private set; } = float.PositiveInfinity;

        /// <summary>
        /// True while the mutant saw prey recently. Noises alone never make it so: a mutant that only heard someone
        /// goes to look, but doesn't tear a door down for them.
        /// </summary>
        public bool IsTrackingPrey => SecondsSinceSeen <= _settings.LoseTrackSeconds;

        /// <summary>Whether the mutant is after someone it saw: chasing, or searching shortly after losing sight.</summary>
        public bool IsHuntingPrey => IsChasing || IsSearching && IsTrackingPrey;

        public bool Allows(Vector3 unitPosition, ICombatTarget target)
        {
            return IsChasing && Senses.Allows(unitPosition, target);
        }

        public void Tick(Vector3 position, float deltaSeconds)
        {
            Senses.Tick(deltaSeconds);
            ICombatTarget visible = Senses.Spot(position, _prey);
            if (visible == null)
            {
                SecondsSinceSeen += deltaSeconds;
                IsChasing = false;
                _searchRemaining = Math.Max(0f, _searchRemaining - deltaSeconds);
                Suspicion = Math.Max(0f, Suspicion - deltaSeconds / _settings.SearchSeconds);
                ListenForMovement(position);
                return;
            }

            SecondsSinceSeen = 0f;
            Remember(visible.Position);
            if (Senses.IsAlert || Senses.IsClose(position, visible.Position))
            {
                Suspicion = 1f;
            }
            else
            {
                float exposure = visible is IStealthTarget stealth ? stealth.VisibilityMultiplier : 1f;
                Suspicion = Math.Min(1f, Suspicion + deltaSeconds * exposure / _settings.DetectionSeconds);
            }

            IsChasing = Suspicion >= 1f;
            if (IsChasing)
            {
                Senses.ConfirmSight();
            }
        }

        public void Hear(Vector3 position, Vector3 source, float radiusMetres)
        {
            if (!IsChasing && Senses.CanHear(position, source, radiusMetres))
            {
                Investigate(source);
            }
        }

        public void HearLoud(Vector3 position, Vector3 source, float radiusMetres)
        {
            if (!IsChasing && Senses.CanHearLoud(position, source, radiusMetres))
            {
                Investigate(source);
            }
        }

        /// <summary>
        /// Holds the search on <paramref name="point"/> while something keeps the mutant busy there, e.g. bashing a
        /// shut door towards it; its own noise must not move the search to the door.
        /// </summary>
        public void KeepSearching(Vector3 point)
        {
            if (!IsChasing)
            {
                Remember(point);
            }
        }

        private void ListenForMovement(Vector3 position)
        {
            float nearest = float.PositiveInfinity;
            foreach (ICombatTarget human in _prey)
            {
                if (!(human is IStealthTarget stealth) || !human.IsAlive || stealth.NoiseRadiusMetres <= 0f)
                {
                    continue;
                }

                float distance = Vector3.Distance(position, human.Position);
                if (distance < nearest && Senses.CanHear(position, human.Position, stealth.NoiseRadiusMetres))
                {
                    nearest = distance;
                    Investigate(human.Position);
                }
            }
        }

        private void Investigate(Vector3 point)
        {
            Suspicion = Math.Max(Suspicion, _settings.NoiseSuspicion);
            Remember(point);
        }

        private void Remember(Vector3 point)
        {
            SearchPoint = point;
            _searchRemaining = _settings.SearchSeconds;
        }

        public bool TryFindNearestPrey(Vector3 position, out Vector3 preyPosition)
        {
            return _nearest.TryFindNearest(position, out preyPosition);
        }
    }
}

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
        private Vector3? _besieged;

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
        /// goes to look, but doesn't tear a door down for them. A besieger always does.
        /// </summary>
        public bool IsTrackingPrey => _besieged.HasValue || SecondsSinceSeen <= _settings.LoseTrackSeconds;

        public bool IsBesieging => _besieged.HasValue;

        /// <summary>
        /// Where a hunting mutant wants to get: to the prey it sees, else to the house it besieges whatever it hears on
        /// the way, else to where it searches.
        /// </summary>
        public Vector3 Quarry => IsChasing || !_besieged.HasValue ? SearchPoint : _besieged.Value;

        /// <summary>While true something shut stands between it and its prey: it knows where they are but can't hit them.</summary>
        public bool IsKeptOut { get; set; }

        /// <summary>Whether the mutant is after someone it saw: chasing, or searching shortly after losing sight.</summary>
        public bool IsHuntingPrey => IsChasing || IsSearching && IsTrackingPrey;

        public bool Allows(Vector3 unitPosition, ICombatTarget target)
        {
            return IsChasing && !IsKeptOut && Senses.Allows(unitPosition, target);
        }

        /// <summary>
        /// From now on the mutant knows its prey is at <paramref name="point"/>: whenever it has nothing else to go after
        /// it heads there and breaks the doors in its way, until <see cref="StopBesieging"/>.
        /// </summary>
        public void Besiege(Vector3 point)
        {
            _besieged = point;
            Remember(point);
        }

        public void StopBesieging()
        {
            _besieged = null;
            _searchRemaining = 0f;
        }

        public void Tick(Vector3 position, float deltaSeconds)
        {
            if (_besieged.HasValue && !IsChasing && !IsSearching)
            {
                Remember(_besieged.Value);
            }

            Senses.Tick(deltaSeconds);
            ICombatTarget visible = Senses.Spot(position, _prey);
            if (visible == null)
            {
                SecondsSinceSeen += deltaSeconds;
                IsChasing = false;
                _searchRemaining = Math.Max(0f, _searchRemaining - deltaSeconds);
                Suspicion = Math.Max(0f, Suspicion - deltaSeconds / _settings.SearchSeconds);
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

        /// <summary>A sound that seemed to come from <paramref name="source"/>; the mutant goes to look, unless it is already after someone.</summary>
        public void Hear(Vector3 source)
        {
            if (!IsChasing)
            {
                Suspicion = Math.Max(Suspicion, _settings.NoiseSuspicion);
                Remember(source);
            }
        }

        /// <summary>Something that is not right lies at <paramref name="point"/>, e.g. a body; the mutant goes to look as it does for a sound.</summary>
        public void Notice(Vector3 point)
        {
            Hear(point);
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

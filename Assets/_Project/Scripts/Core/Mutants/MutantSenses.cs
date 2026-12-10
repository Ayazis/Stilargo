using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// What one mutant notices. A calm mutant only sees prey in front of it (its view cone) with nothing in between;
    /// once it has seen prey it stays alert for a while and watches all around. It leaves soldiers inside buildings
    /// alone until it is shot at (provoked). Positions are world space, Y up; angles are on the ground plane.
    /// </summary>
    public sealed class MutantSenses : ITargetFilter
    {
        private const float DegreesToRadians = MathF.PI / 180f;
        private const float MinFacingLength = 0.0001f;
        private const float Half = 0.5f;

        private readonly MutantSettings _settings;
        private readonly ISightLine _sightLine;
        private readonly IShelteredTargets _shelters;
        private readonly float _halfViewCosine;
        private Vector2 _facing = Vector2.UnitY;
        private float _alertSecondsLeft;
        private float _provokedSecondsLeft;

        public MutantSenses(MutantSettings settings, ISightLine sightLine, IShelteredTargets shelters)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _sightLine = sightLine ?? throw new ArgumentNullException(nameof(sightLine));
            _shelters = shelters ?? throw new ArgumentNullException(nameof(shelters));
            _halfViewCosine = MathF.Cos(settings.ViewAngleDegrees * Half * DegreesToRadians);
        }

        /// <summary>True for a while after it last saw prey: it then sees all around, not only ahead.</summary>
        public bool IsAlert => _alertSecondsLeft > 0f;

        /// <summary>True for a while after it was shot at: it then also goes after soldiers inside buildings.</summary>
        public bool IsProvoked => _provokedSecondsLeft > 0f;

        /// <summary>Turns the view cone; a direction with no ground-plane part keeps the old facing.</summary>
        public void Face(Vector3 direction)
        {
            var flat = new Vector2(direction.X, direction.Z);
            if (flat.Length() < MinFacingLength)
            {
                return;
            }

            _facing = Vector2.Normalize(flat);
        }

        /// <summary>Being shot at makes it alert and lets it fight back against soldiers in buildings.</summary>
        public void Provoke()
        {
            _provokedSecondsLeft = _settings.ProvokedMemorySeconds;
            _alertSecondsLeft = Math.Max(_alertSecondsLeft, _settings.AlertMemorySeconds);
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            _alertSecondsLeft = Math.Max(0f, _alertSecondsLeft - deltaSeconds);
            _provokedSecondsLeft = Math.Max(0f, _provokedSecondsLeft - deltaSeconds);
        }

        /// <summary>Looks for prey within sight range; seeing any keeps the mutant alert.</summary>
        public bool Spot(Vector3 position, IReadOnlyList<ICombatTarget> prey)
        {
            if (prey == null)
            {
                throw new ArgumentNullException(nameof(prey));
            }

            for (int i = 0; i < prey.Count; i++)
            {
                ICombatTarget target = prey[i];
                if (target != null && GroundDistance.Between(position, target.Position) <= _settings.SightRangeMetres && Allows(position, target))
                {
                    _alertSecondsLeft = _settings.AlertMemorySeconds;
                    return true;
                }
            }

            return false;
        }

        /// <summary>The checks on top of sight range: alive, not sheltered (unless provoked), in the cone (unless alert), in view.</summary>
        public bool Allows(Vector3 unitPosition, ICombatTarget target)
        {
            if (target == null || !target.IsAlive)
            {
                return false;
            }

            if (!IsProvoked && _shelters.IsSheltered(target))
            {
                return false;
            }

            if (!IsAlert && !IsInViewCone(unitPosition, target.Position))
            {
                return false;
            }

            return _sightLine.IsClear(unitPosition, target.Position);
        }

        private bool IsInViewCone(Vector3 from, Vector3 to)
        {
            var offset = new Vector2(to.X - from.X, to.Z - from.Z);
            float length = offset.Length();
            if (length < MinFacingLength)
            {
                return true;
            }

            return Vector2.Dot(offset / length, _facing) >= _halfViewCosine;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// A calm mutant watches its view cone and immediate surroundings. Confirmed prey temporarily widens that to
    /// all directions. Garrisoned soldiers stay sheltered until the mutant is provoked.
    /// </summary>
    public sealed class MutantSenses : ITargetFilter
    {
        private const float DegreesToRadians = MathF.PI / 180f;
        private const float MinFacingLength = 0.0001f;
        private const float Half = 0.5f;
        private const float OutlinePrecisionMetres = 0.08f;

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

        /// <summary>Finds the nearest visible human, matching the combat system's target priority.</summary>
        public ICombatTarget Spot(Vector3 position, IReadOnlyList<ICombatTarget> prey)
        {
            if (prey == null)
            {
                throw new ArgumentNullException(nameof(prey));
            }

            ICombatTarget nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < prey.Count; i++)
            {
                ICombatTarget target = prey[i];
                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                float distance = GroundDistance.Between(position, target.Position);
                if (distance < best && Allows(position, target))
                {
                    nearest = target;
                    best = distance;
                }
            }

            return nearest;
        }

        public void ConfirmSight()
        {
            _alertSecondsLeft = _settings.AlertMemorySeconds;
        }

        public bool IsClose(Vector3 from, Vector3 to)
        {
            return Vector3.Distance(from, to) <= _settings.CloseAwarenessMetres;
        }

        /// <summary>Ordinary noise (footsteps, searching, doors) reaches only along open ways: walls and shut doors stop it.</summary>
        public bool CanHear(Vector3 from, Vector3 point, float radiusMetres)
        {
            return IsWithin(from, point, radiusMetres) && _sightLine.IsAudible(from, point);
        }

        /// <summary>A gunshot is loud enough to carry through walls, but only for part of its range.</summary>
        public bool CanHearLoud(Vector3 from, Vector3 point, float radiusMetres)
        {
            return IsWithin(from, point, radiusMetres)
                && (Vector3.Distance(from, point) <= radiusMetres * _settings.ObstructedNoiseFraction || _sightLine.IsAudible(from, point));
        }

        private static bool IsWithin(Vector3 from, Vector3 point, float radiusMetres)
        {
            return radiusMetres > 0f && Vector3.Distance(from, point) <= radiusMetres;
        }

        /// <summary>Close movement catches the eye even from behind, but never through an obstacle.</summary>
        public bool Allows(Vector3 unitPosition, ICombatTarget target)
        {
            if (target == null || !target.IsAlive)
            {
                return false;
            }

            float exposure = target is IStealthTarget stealth ? stealth.VisibilityMultiplier : 1f;
            if (GroundDistance.Between(unitPosition, target.Position) > RangeFor(exposure))
            {
                return false;
            }

            if (!IsAlert && !IsClose(unitPosition, target.Position) && !IsInViewCone(unitPosition, target.Position))
            {
                return false;
            }

            return (IsProvoked || !_shelters.IsSheltered(target)) && _sightLine.IsClear(unitPosition, target.Position);
        }

        /// <summary>One ray of the hover outline, clipped against the same obstacles as actual detection.</summary>
        public Vector3 SightEnd(Vector3 origin, float bearingDegrees, float exposure)
        {
            float angle = bearingDegrees * DegreesToRadians;
            float cosine = MathF.Cos(angle);
            float sine = MathF.Sin(angle);
            var direction = new Vector3(_facing.X * cosine + _facing.Y * sine, 0f, _facing.Y * cosine - _facing.X * sine);
            float far = RangeFor(exposure);
            if (!IsAlert && cosine < _halfViewCosine)
            {
                far = Math.Min(far, _settings.CloseAwarenessMetres);
            }

            Vector3 end = origin + direction * far;
            if (_sightLine.IsClear(origin, end))
            {
                return end;
            }

            float near = 0f;
            while (far - near > OutlinePrecisionMetres)
            {
                float middle = near + (far - near) * Half;
                if (middle == near || middle == far)
                {
                    break;
                }

                if (_sightLine.IsClear(origin, origin + direction * middle))
                {
                    near = middle;
                }
                else
                {
                    far = middle;
                }
            }

            return origin + direction * near;
        }

        private float RangeFor(float exposure)
        {
            float range = _settings.SightRangeMetres;
            return IsAlert ? range : Math.Min(range, Math.Max(_settings.CloseAwarenessMetres, range * exposure));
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

using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Cover;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Cover
{
    /// <summary>
    /// Sends an idle, suppressed unit to cover on its own: after a short search (quicker with Assault skill) it walks
    /// to the best free cover point that faces the shooter, and moves on when it is flanked there. Move orders always
    /// win, garrisoned units stay put, and retreating stays the player's call.
    /// </summary>
    [RequireComponent(typeof(CombatUnit))]
    public sealed class CoverSeeker : MonoBehaviour
    {
        private CombatUnit _unit;
        private CoverMap _map;
        private CoverChoice _choice;
        private CoverClaims _claims;
        private float _searchSeconds;

        public void Construct(CoverMap map, CoverChoice choice, CoverClaims claims)
        {
            if (_unit != null)
            {
                throw new InvalidOperationException($"{name} already has a {nameof(CoverSeeker)}.");
            }

            _map = map ?? throw new ArgumentNullException(nameof(map));
            _choice = choice ?? throw new ArgumentNullException(nameof(choice));
            _claims = claims ?? throw new ArgumentNullException(nameof(claims));
            _unit = GetComponent<CombatUnit>();
            _unit.Downed += ReleaseCover;
            _unit.Died += ReleaseCover;
        }

        private void Update()
        {
            if (_unit == null || !_unit.IsAlive || !_unit.CanWalk || _unit.Orders == null)
            {
                return;
            }

            if (!_unit.Orders.IsIdle)
            {
                return;
            }

            ReleaseCoverWhenAway();
            Suppression suppression = _unit.Suppression;
            if (!suppression.IsSuppressed || !suppression.HasThreat || IsWellCovered(suppression.ThreatPosition))
            {
                _searchSeconds = 0f;
                return;
            }

            _searchSeconds += Time.deltaTime;
            if (_searchSeconds < _choice.SearchSecondsFor(AssaultLevel()))
            {
                return;
            }

            _searchSeconds = 0f;
            TakeCover(suppression.ThreatPosition);
        }

        private bool IsWellCovered(System.Numerics.Vector3 threat)
        {
            return _map.TryFindCoverAt(_unit.Position, out CoverPoint point) && !_choice.IsFlanked(point, threat);
        }

        private void TakeCover(System.Numerics.Vector3 threat)
        {
            float radius = _choice.SearchRadiusFor(AssaultLevel());
            CoverPoint point = _choice.Choose(_map.PointsNear(_unit.Position, radius), threat, candidate => _claims.IsFreeFor(candidate, this));
            if (point == null || !_claims.TryClaim(point, this))
            {
                return;
            }

            _unit.Orders.MoveTo(point.Position);
        }

        // An idle unit that is no longer on its claimed point gave it up (it was ordered elsewhere or pushed off).
        private void ReleaseCoverWhenAway()
        {
            if (!_claims.TryGetClaim(this, out CoverPoint claimed))
            {
                return;
            }

            if (!_map.TryFindCoverAt(_unit.Position, out CoverPoint here) || here != claimed)
            {
                ReleaseCover();
            }
        }

        private void ReleaseCover()
        {
            _claims.Release(this);
        }

        private int AssaultLevel()
        {
            Soldier soldier = _unit.Soldier;
            return soldier == null ? 0 : soldier.Skills.LevelOf(Skill.Assault);
        }
    }
}

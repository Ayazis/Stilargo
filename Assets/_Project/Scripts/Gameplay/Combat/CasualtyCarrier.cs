using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using UnityEngine;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>
    /// Lets a soldier pick up a downed teammate and carry them; reaching the door of a claimed house saves them.
    /// The carrier moves slower and can't hit anything while its hands are full.
    /// </summary>
    [RequireComponent(typeof(CombatUnit))]
    public sealed class CasualtyCarrier : MonoBehaviour, ICasualtyCarrier, IImpairment
    {
        private const float NoEffect = 1f;
        private const float HandsFullHitChance = 0f;
        private const float CarryHeightMetres = 0.6f;

        private CombatUnit _self;
        private InjurySettings _settings;
        private IReadOnlyList<CombatUnit> _downedTeammates;
        private TeamShelters _shelters;
        private CombatUnit _patient;

        public bool IsCarrying => _patient != null;

        public bool CanPickUp => _self != null && _self.IsAlive && !IsCarrying && NearestFreePatient() != null;

        public float HitChanceMultiplier => IsCarrying ? HandsFullHitChance : NoEffect;

        public float MoveSpeedMultiplier => IsCarrying ? _settings.CarrierMoveSpeedMultiplier : NoEffect;

        /// <param name="downedTeammates">Live list of this team's downed units.</param>
        public void Construct(InjurySettings settings, IReadOnlyList<CombatUnit> downedTeammates, TeamShelters shelters)
        {
            if (_self != null)
            {
                throw new InvalidOperationException($"{name} already has a {nameof(CasualtyCarrier)}.");
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _downedTeammates = downedTeammates ?? throw new ArgumentNullException(nameof(downedTeammates));
            _shelters = shelters ?? throw new ArgumentNullException(nameof(shelters));
            _self = GetComponent<CombatUnit>();
            _self.AddImpairment(this);
            _self.Downed += PutDown;
        }

        public void PickUp()
        {
            CombatUnit patient = NearestFreePatient();
            if (patient == null || !_self.IsAlive || IsCarrying)
            {
                return;
            }

            _patient = patient;
            _patient.MarkCarried();
        }

        public void PutDown()
        {
            if (_patient != null)
            {
                _patient.MarkPutDown();
            }

            _patient = null;
        }

        private void LateUpdate()
        {
            if (_patient == null)
            {
                return;
            }

            if (!_patient.IsDown)
            {
                PutDown();
                return;
            }

            _patient.transform.position = transform.position + (Vector3.up * CarryHeightMetres);
            if (_shelters.IsNear(_self.Position))
            {
                CombatUnit saved = _patient;
                PutDown();
                saved.Rescue();
            }
        }

        private CombatUnit NearestFreePatient()
        {
            CombatUnit nearest = null;
            float nearestDistance = _settings.CarryPickUpRangeMetres;
            foreach (CombatUnit candidate in _downedTeammates)
            {
                if (candidate == null || candidate.IsCarried)
                {
                    continue;
                }

                float distance = GroundDistance.Between(_self.Position, candidate.Position);
                if (distance <= nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }
    }
}

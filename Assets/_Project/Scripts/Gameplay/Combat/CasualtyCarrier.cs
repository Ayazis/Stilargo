using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>
    /// Lets a soldier pick up a downed teammate and carry them; reaching the door of a claimed house saves them.
    /// Given a <see cref="BodyHaul"/>, it also lugs felled mutants about; a teammate in reach goes first.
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
        private BodyHaul _bodies;

        public bool IsCarrying => _patient != null || IsCarryingBody;

        public bool CanPickUp => _self != null && _self.IsAlive && !IsCarrying && (NearestFreePatient() != null || IsBodyInReach);

        public bool HandlesBody => IsCarryingBody || (!IsCarrying && NearestFreePatient() == null && IsBodyInReach);

        public bool CanHideBody => IsCarryingBody && _bodies.CanHide(_self.Position);

        private bool IsCarryingBody => _bodies != null && _bodies.IsCarrying;

        private bool IsBodyInReach => _bodies != null && _bodies.CanPickUp(_self.Position, _settings.CarryPickUpRangeMetres);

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
            _self.Downed += LetGo;
        }

        /// <summary>From now on this soldier can carry felled mutants too.</summary>
        public void AlsoHaul(BodyHaul bodies)
        {
            _bodies = bodies ?? throw new ArgumentNullException(nameof(bodies));
        }

        public void PickUp()
        {
            if (!_self.IsAlive || IsCarrying)
            {
                return;
            }

            CombatUnit patient = NearestFreePatient();
            if (patient == null)
            {
                _bodies?.PickUp(_self.Position, _settings.CarryPickUpRangeMetres);
                return;
            }

            _patient = patient;
            _patient.MarkCarried();
        }

        public void PutDown()
        {
            if (!IsCarryingBody)
            {
                PutPatientDown();
                return;
            }

            // Laid down on the water or inside a garrison, a sleeping mutant could never stand up again.
            if (_self.IsOnFoot)
            {
                _bodies.PutDown(_self.Position);
            }
        }

        // A carrier that goes down drops everything where it falls.
        private void LetGo()
        {
            PutPatientDown();
            _bodies?.Drop(_self.Position);
        }

        private void PutPatientDown()
        {
            if (_patient != null)
            {
                _patient.MarkPutDown();
            }

            _patient = null;
        }

        private void LateUpdate()
        {
            Vector3 shoulder = transform.position + (Vector3.up * CarryHeightMetres);
            _bodies?.Follow(shoulder.ToNumerics());
            if (_patient == null)
            {
                return;
            }

            if (!_patient.IsDown)
            {
                PutPatientDown();
                return;
            }

            _patient.transform.position = shoulder;
            if (_shelters.IsNear(_self.Position))
            {
                CombatUnit saved = _patient;
                PutPatientDown();
                saved.Rescue();
            }
        }

        private CombatUnit NearestFreePatient()
        {
            CombatUnit nearest = null;
            float nearestDistance = _settings.CarryPickUpRangeMetres;
            foreach (CombatUnit candidate in _downedTeammates)
            {
                if (candidate == null || candidate.IsCarried || !candidate.CanBeCarried)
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

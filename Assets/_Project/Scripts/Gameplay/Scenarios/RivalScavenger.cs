using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Scenarios;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Scenarios
{
    /// <summary>
    /// The rival scavenger in the world: a soldier nobody controls, who joins the player, walks off or falls, as
    /// <see cref="ScavengerMeeting"/> decides.
    /// </summary>
    public sealed class RivalScavenger : MonoBehaviour
    {
        private ScavengerMeeting _meeting;
        private ScavengerSettings _settings;
        private CombatInstaller _combat;
        private CombatUnit _body;
        private CombatUnit _speaker;
        private Vector3 _wayOut;
        private bool _isLeaving;

        /// <param name="places">Where they stand, and where they walk to when they leave.</param>
        public void Construct(ScavengerMeeting meeting, ScavengerSettings settings, CombatInstaller combat, (Vector3 spot, Vector3 wayOut) places)
        {
            _meeting = meeting ?? throw new ArgumentNullException(nameof(meeting));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _combat = combat != null ? combat : throw new ArgumentNullException(nameof(combat));
            _wayOut = places.wayOut;
            _body = combat.AddBystander(places.spot);
            _meeting.Decided += Act;
            _meeting.Shouted += radius => _combat.Sounds.Make(_body.Position, radius);
        }

        private void Update()
        {
            if (_meeting == null)
            {
                return;
            }

            if (_isLeaving)
            {
                Leave();
                return;
            }

            if (!_meeting.IsDecided)
            {
                _speaker = NearestSoldier();
                _meeting.Approach(_speaker == null ? null : _speaker.Combat.Gear);
                if (_speaker != null)
                {
                    Vector3 towards = Vector3.ProjectOnPlane(_speaker.transform.position - _body.transform.position, Vector3.up);
                    _body.transform.rotation = Quaternion.LookRotation(towards);
                }
            }
        }

        private void Act(ScavengerChoice choice)
        {
            switch (choice)
            {
                case ScavengerChoice.Trust:
                    _body.Combat.Gear.TakePistol();
                    _combat.WelcomeBystander(_body);
                    break;
                case ScavengerChoice.Trade:
                    _body.Orders.MoveTo(_wayOut.ToNumerics());
                    _isLeaving = true;
                    break;
                case ScavengerChoice.TakeDown:
                    _speaker.Combat.UseHands(HandAction.Takedown, _body.Position);
                    _speaker.Combat.Gear.TakePistol();
                    _body.LieIll();
                    break;
            }
        }

        private void Leave()
        {
            if (_body.Orders.IsIdle)
            {
                _body.gameObject.SetActive(false);
                _isLeaving = false;
            }
        }

        private CombatUnit NearestSoldier()
        {
            CombatUnit nearest = null;
            float best = _settings.MeetingMetres;
            IReadOnlyList<ICombatTarget> soldiers = _combat.LivePlayerUnits;
            for (int index = 0; index < soldiers.Count; index++)
            {
                if (!(soldiers[index] is CombatUnit soldier) || !soldier.IsAlive || !_combat.IsInSight(_body.Position))
                {
                    continue;
                }

                float distance = Vector3.Distance(soldier.transform.position, _body.transform.position);
                if (distance <= best)
                {
                    nearest = soldier;
                    best = distance;
                }
            }

            return nearest;
        }
    }
}

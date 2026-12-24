using System;
using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>For photo tours: keeps one thing in a soldier's hands, and the soldier in the picture whatever comes near.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GearShowcase : MonoBehaviour
    {
        private const float FloorSearchMetres = 2f;

        private SoldierActions _actions;
        private TourGear _gear;
        private NavMeshAgent _agent;
        private Vector3 _floor;
        private Quaternion _heading;

        public void Construct(TourGear gear, UnitCombat combat, SoldierActions actions)
        {
            if (combat == null || combat.Gear == null || actions == null)
            {
                throw new ArgumentException("Only a soldier with gear and gestures can show it.", nameof(combat));
            }

            _gear = gear;
            _actions = actions;
            _agent = GetComponent<NavMeshAgent>();
            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit floor, FloorSearchMetres, NavMesh.AllAreas))
            {
                throw new InvalidOperationException($"No floor under the soldier at {transform.position}.");
            }

            _floor = floor.position;
            _heading = transform.rotation;
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            Hold(combat);
        }

        private void Hold(UnitCombat combat)
        {
            switch (_gear)
            {
                case TourGear.Rifle:
                    combat.Arm();
                    combat.Gear.Equip(Equipment.Rifle);
                    return;
                case TourGear.Pistol:
                    combat.Gear.TakePistol();
                    combat.Gear.Equip(Equipment.Pistol);
                    return;
                case TourGear.Knife:
                    combat.Gear.TakeKnife();
                    combat.Gear.Equip(Equipment.Melee);
                    return;
                default:
                    return;
            }
        }

        private void Update()
        {
            _agent.nextPosition = _floor;
            transform.SetPositionAndRotation(_floor + (Vector3.up * _agent.baseOffset), _heading);
            if (_gear == TourGear.Bandage && !_actions.IsBusy)
            {
                _actions.Begin(HandAction.Bandage, default);
            }
        }
    }
}

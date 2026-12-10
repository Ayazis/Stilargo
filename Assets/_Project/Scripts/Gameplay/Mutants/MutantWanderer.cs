using System;
using Stilargo.Core.Mutants;
using Stilargo.Core.Orders;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Lets an idle mutant shamble around its group's home. As soon as it sees prey it drops its wander
    /// orders, so the aggressive combat stance takes over and chases. Keeps its senses facing where the body
    /// faces, and provokes them when the mutant is shot at or hurt.
    /// </summary>
    public sealed class MutantWanderer : MonoBehaviour
    {
        private const float DestinationSnapMetres = 4f;

        private CombatUnit _unit;
        private MutantWander _wander;
        private MutantMind _mind;
        private float _lastHealthFraction;

        private bool IsConstructed => _unit != null;

        public void Construct(CombatUnit unit, MutantWander wander, MutantMind mind)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _wander = wander ?? throw new ArgumentNullException(nameof(wander));
            _mind = mind ?? throw new ArgumentNullException(nameof(mind));
            _lastHealthFraction = unit.HealthFraction;
        }

        private void Update()
        {
            if (!IsConstructed || !_unit.IsAlive || _unit.Orders == null)
            {
                return;
            }

            UpdateSenses();
            IUnitOrders orders = _unit.Orders;
            if (_mind.SeesPrey(_unit.Position))
            {
                StopWandering(orders);
                return;
            }

            if (!orders.IsIdle)
            {
                return;
            }

            if (_mind.TryFindNearestPrey(_unit.Position, out System.Numerics.Vector3 prey))
            {
                _wander.DriftHomeToward(prey);
            }

            if (_wander.TryNextDestination(Time.deltaTime, out System.Numerics.Vector3 destination))
            {
                TryWalkTo(orders, destination.ToUnity());
            }
        }

        // Shots aimed at the mutant (hit or miss) leave a threat in its suppression; turret hits only show as lost health.
        private void UpdateSenses()
        {
            MutantSenses senses = _mind.Senses;
            senses.Tick(Time.deltaTime);
            senses.Face(transform.forward.ToNumerics());
            bool wasHurt = _unit.HealthFraction < _lastHealthFraction;
            _lastHealthFraction = _unit.HealthFraction;
            if (wasHurt || _unit.Suppression.HasThreat)
            {
                senses.Provoke();
            }
        }

        // A wander point off the map or inside a building is skipped; the next stop picks another.
        private static void TryWalkTo(IUnitOrders orders, Vector3 destination)
        {
            if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, DestinationSnapMetres, NavMesh.AllAreas))
            {
                return;
            }

            orders.MoveTo(hit.position.ToNumerics());
        }

        private static void StopWandering(IUnitOrders orders)
        {
            if (orders.IsIdle)
            {
                return;
            }

            orders.Stop();
        }
    }
}

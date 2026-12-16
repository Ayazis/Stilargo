using System;
using Stilargo.Core.Orders;
using Stilargo.Gameplay.City;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Units
{
    /// <summary>
    /// Drives a NavMeshAgent for Core's <see cref="UnitOrders"/>.
    /// </summary>
    public sealed class NavMeshNavigationAgent : INavigationAgent
    {
        private readonly NavMeshAgent _agent;
        private System.Numerics.Vector3? _nextDestination;
        private bool _hasNewOrder;

        public NavMeshNavigationAgent(NavMeshAgent agent)
        {
            if (agent == null)
            {
                throw new ArgumentNullException(nameof(agent));
            }

            _agent = agent;
            _agent.autoTraverseOffMeshLink = false;
        }

        /// <summary>Keep move orders queued while the ferry carries the agent, including combat-initiated trips.</summary>
        public bool IsCrossing()
        {
            if (!_agent.enabled || !_agent.isOnOffMeshLink)
            {
                return false;
            }

            OffMeshLinkData link = _agent.currentOffMeshLinkData;
            if (link.owner is CanalFerry ferry)
            {
                ferry.WaitForBoat(_agent, Disembark);
            }
            else
            {
                _agent.CompleteOffMeshLink();
            }

            return true;
        }

        public void SetDestination(System.Numerics.Vector3 destination)
        {
            if (DeferUntilLanding(destination))
            {
                return;
            }

            _hasNewOrder = false;
            _agent.isStopped = false;

            if (!_agent.SetDestination(destination.ToUnity()))
            {
                throw new InvalidOperationException($"{_agent.name} could not request a path to {destination}.");
            }
        }

        public void Halt()
        {
            if (!DeferUntilLanding(null))
            {
                _hasNewOrder = false;
                _agent.ResetPath();
            }
        }

        private bool DeferUntilLanding(System.Numerics.Vector3? destination)
        {
            if (!_agent.enabled || !_agent.isOnOffMeshLink || !(_agent.currentOffMeshLinkData.owner is CanalFerry ferry))
            {
                return false;
            }

            // Waiting passengers can turn back. Riders already on the water finish the trip first.
            if (!ferry.Aboard(_agent) && (!destination.HasValue || ferry.IsOnOriginBank(_agent, destination.Value.Z)))
            {
                CanalFerry.PutAshore(_agent);
                _hasNewOrder = false;
                return false;
            }

            _hasNewOrder = true;
            _nextDestination = destination;
            return true;
        }

        private void Disembark()
        {
            _agent.CompleteOffMeshLink();
            if (!_hasNewOrder)
            {
                return;
            }

            _hasNewOrder = false;
            if (_nextDestination.HasValue)
            {
                SetDestination(_nextDestination.Value);
            }
            else
            {
                _agent.ResetPath();
            }
        }
    }
}

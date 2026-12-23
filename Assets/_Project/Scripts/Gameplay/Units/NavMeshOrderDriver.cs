using System;
using Stilargo.Core.Orders;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Units
{
    /// <summary>
    /// Runs Core's <see cref="UnitOrders"/> on a NavMeshAgent and reports arrivals. Shared by player units and
    /// AI-driven units, so both detect "arrived" the same way.
    /// </summary>
    public sealed class NavMeshOrderDriver
    {
        // Slack on top of stoppingDistance so float noise near the target still counts as arrived.
        private const float ArrivalTolerance = 0.1f;
        // Covers a pivot at the body's centre, about a metre above the NavMesh, plus some slack.
        private const float NavMeshSampleRadius = 2f;
        // A carving obstacle that was just turned off leaves the NavMesh a frame or two later; repath after that.
        private const int CarveUpdateFrames = 2;

        private readonly NavMeshAgent _agent;
        private readonly NavMeshNavigationAgent _navigation;
        private int _lastOrderFrame = -1;
        private int _repathFrame = -1;
        private IWayOpener _wayOpener;
        private IShutWay _shutWay;
        private bool _isRouteStale;

        /// <summary>Places the agent on the NavMesh, so call it after the NavMesh is baked.</summary>
        public NavMeshOrderDriver(NavMeshAgent agent)
        {
            if (agent == null)
            {
                throw new ArgumentNullException(nameof(agent));
            }

            _agent = agent;
            PlaceOnNavMesh();
            _navigation = new NavMeshNavigationAgent(agent);
            Orders = new UnitOrders(_navigation);

            // The driver owns these orders for its whole life, so this subscription never needs removing.
            Orders.WaypointsChanged += OnWaypointsChanged;
        }

        public UnitOrders Orders { get; }

        /// <summary>Call every frame.</summary>
        public void ReportArrival()
        {
            if (_navigation.IsCrossing() || Orders.IsIdle)
            {
                return;
            }

            if (_repathFrame >= 0)
            {
                RepathWhenDue();
                return;
            }

            if (_isRouteStale)
            {
                PlanRoute();
                return;
            }

            if (_shutWay != null)
            {
                HeadForShutWay();
                return;
            }

            if (HasArrived())
            {
                Orders.NotifyWaypointReached();
            }
        }

        /// <summary>Lets the way lead through what <paramref name="opener"/> can open, e.g. shut doors.</summary>
        public void UseWayOpener(IWayOpener opener)
        {
            _wayOpener = opener ?? throw new ArgumentNullException(nameof(opener));
        }

        private void OnWaypointsChanged()
        {
            _lastOrderFrame = Time.frameCount;
            _repathFrame = -1;
            _isRouteStale = true;
        }

        // The NavMesh has no way through anything shut, so the unit first walks to it, opens it and goes on from there.
        private void PlanRoute()
        {
            _isRouteStale = false;
            bool wasDetouring = _shutWay != null;
            _shutWay = _wayOpener?.FirstShutOnTheWay(_agent.transform.position.ToNumerics(), Orders.Waypoints[0]);
            if (_shutWay != null)
            {
                WalkTo(_shutWay.StandPoint);
            }
            else if (wasDetouring)
            {
                WalkTo(Orders.Waypoints[0]);
            }
        }

        private void HeadForShutWay()
        {
            if (_shutWay.TryOpen(_agent.transform.position.ToNumerics()))
            {
                _shutWay = null;
                _repathFrame = Time.frameCount + CarveUpdateFrames;
                return;
            }

            // It can't be opened after all, e.g. barricaded meanwhile: walk as far as the way goes.
            if (HasArrived())
            {
                _shutWay = null;
                WalkTo(Orders.Waypoints[0]);
            }
        }

        private void RepathWhenDue()
        {
            if (Time.frameCount < _repathFrame)
            {
                return;
            }

            _repathFrame = -1;
            _isRouteStale = true;
            WalkTo(Orders.Waypoints[0]);
        }

        private void WalkTo(System.Numerics.Vector3 destination)
        {
            _lastOrderFrame = Time.frameCount;
            _navigation.SetDestination(destination);
        }

        private bool HasArrived()
        {
            // A destination set this frame can report remainingDistance 0 before its path exists.
            if (_lastOrderFrame == Time.frameCount || _agent.pathPending)
            {
                return false;
            }

            return _agent.remainingDistance <= _agent.stoppingDistance + ArrivalTolerance;
        }

        private void PlaceOnNavMesh()
        {
            Vector3 position = _agent.transform.position;
            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, NavMeshSampleRadius, NavMesh.AllAreas))
            {
                throw new InvalidOperationException($"{_agent.name} at {position} is not on the NavMesh.");
            }

            _agent.enabled = true;
            _agent.Warp(hit.position);
        }
    }
}

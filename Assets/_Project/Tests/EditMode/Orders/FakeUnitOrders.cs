using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Orders;

namespace Stilargo.Tests.EditMode.Orders
{
    public sealed class FakeUnitOrders : IUnitOrders
    {
        // Never raised: the group order tests only check which orders were given.
        public event Action DestinationReached
        {
            add { }
            remove { }
        }

        private bool _hasArrived;

        public bool IsIdle => _hasArrived || MoveTargets.Count == 0 && QueuedTargets.Count == 0;

        public List<Vector3> MoveTargets { get; } = new List<Vector3>();

        public List<Vector3> QueuedTargets { get; } = new List<Vector3>();

        public int StopCount { get; private set; }

        public bool IsJogging { get; private set; }

        public int OrdersGiven => MoveTargets.Count + QueuedTargets.Count + StopCount;

        /// <summary>The walk ended: idle again, without a new order.</summary>
        public void Arrive()
        {
            _hasArrived = true;
        }

        public void Jog()
        {
            IsJogging = true;
        }

        public void MoveTo(Vector3 destination)
        {
            _hasArrived = false;
            MoveTargets.Add(destination);
        }

        public void QueueMoveTo(Vector3 destination)
        {
            _hasArrived = false;
            QueuedTargets.Add(destination);
        }

        public void Stop()
        {
            StopCount++;
        }
    }
}

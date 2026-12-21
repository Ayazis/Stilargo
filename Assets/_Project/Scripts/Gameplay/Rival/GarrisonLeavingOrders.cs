using System;
using System.Numerics;
using Stilargo.Core.Orders;
using Stilargo.Gameplay.Garrison;

namespace Stilargo.Gameplay.Rival
{
    /// <summary>
    /// The rival's move orders for one unit: a new move takes the unit out of its building first, the way a player's
    /// move order does. Stopping a garrisoned unit does nothing, since it already stands still in its slot; stopping
    /// one on its way into a building calls that off too, so it is not left waiting for a door it never reaches.
    /// </summary>
    public sealed class GarrisonLeavingOrders : IUnitOrders
    {
        private readonly IUnitOrders _orders;
        private readonly GarrisonOccupant _occupant;

        public GarrisonLeavingOrders(IUnitOrders orders, GarrisonOccupant occupant)
        {
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            if (occupant == null)
            {
                throw new ArgumentNullException(nameof(occupant));
            }

            _occupant = occupant;
        }

        public event Action DestinationReached
        {
            add => _orders.DestinationReached += value;
            remove => _orders.DestinationReached -= value;
        }

        public bool IsIdle => _orders.IsIdle;

        public bool IsJogging => _orders.IsJogging;

        public int OrdersGiven => _orders.OrdersGiven;

        public void Jog()
        {
            _orders.Jog();
        }

        public void MoveTo(Vector3 destination)
        {
            _occupant.Leave();
            _orders.MoveTo(destination);
        }

        public void QueueMoveTo(Vector3 destination)
        {
            _occupant.Leave();
            _orders.QueueMoveTo(destination);
        }

        public void Stop()
        {
            if (_occupant.IsGarrisoned)
            {
                return;
            }

            _occupant.Leave();
            _orders.Stop();
        }
    }
}

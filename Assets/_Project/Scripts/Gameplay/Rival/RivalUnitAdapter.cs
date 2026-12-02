using System;
using Stilargo.Core.Garrison;
using Stilargo.Core.Orders;
using Stilargo.Core.Rival;
using Stilargo.Core.Scavenging;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Garrison;

namespace Stilargo.Gameplay.Rival
{
    /// <summary>Presents an enemy <see cref="CombatUnit"/>, its AI orders and its garrison occupant to Core's rival brain.</summary>
    public sealed class RivalUnitAdapter : IRivalUnit
    {
        private readonly CombatUnit _unit;
        private readonly GarrisonOccupant _occupant;

        /// <param name="orders">The unit's own move orders; this adapter makes them leave the garrison on a new move.</param>
        public RivalUnitAdapter(CombatUnit unit, IUnitOrders orders, GarrisonOccupant occupant)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            if (occupant == null)
            {
                throw new ArgumentNullException(nameof(occupant));
            }

            _unit = unit;
            _occupant = occupant;
            Orders = new GarrisonLeavingOrders(orders, occupant);
        }

        public System.Numerics.Vector3 Position => _unit.Position;

        // A destroyed unit compares equal to null in Unity, so check that before asking its health.
        public bool IsAlive => _unit != null && _unit.IsAlive;

        public float HealthFraction => _unit.HealthFraction;

        public IUnitOrders Orders { get; }

        public LootCarrier Carrier { get; } = new LootCarrier();

        public bool IsGarrisoned => _occupant.IsGarrisoned;

        public bool IsBoundFor(GarrisonBuilding building)
        {
            return _occupant.IsBoundFor(building);
        }

        public void Garrison(GarrisonBuilding building)
        {
            _occupant.Enter(building);
        }
    }
}

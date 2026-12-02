using System.Numerics;
using Stilargo.Core.Garrison;
using Stilargo.Core.Orders;
using Stilargo.Core.Scavenging;

namespace Stilargo.Core.Rival
{
    /// <summary>One unit the rival commands. Positions are world space, Y up.</summary>
    public interface IRivalUnit
    {
        /// <summary>Only read while <see cref="IsAlive"/>; a destroyed unit can no longer report it.</summary>
        Vector3 Position { get; }

        bool IsAlive { get; }

        /// <summary>Share of the unit's hit points left, 0 to 1. Only read while <see cref="IsAlive"/>.</summary>
        float HealthFraction { get; }

        /// <summary>Move orders. A new move order takes a garrisoned unit out of its building first.</summary>
        IUnitOrders Orders { get; }

        LootCarrier Carrier { get; }

        /// <summary>True while the unit stands in a building's garrison slot.</summary>
        bool IsGarrisoned { get; }

        /// <summary>True while the unit stands in, or walks to, a slot of <paramref name="building"/>.</summary>
        bool IsBoundFor(GarrisonBuilding building);

        /// <summary>Walks to the building's entrance and takes a free slot, or waits at the door when it is full.</summary>
        void Garrison(GarrisonBuilding building);
    }
}

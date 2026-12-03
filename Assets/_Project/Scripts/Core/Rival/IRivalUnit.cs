using System.Numerics;
using Stilargo.Core.Garrison;
using Stilargo.Core.Injuries;
using Stilargo.Core.Orders;
using Stilargo.Core.Scavenging;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Rival
{
    /// <summary>One unit the rival commands. Positions are world space, Y up.</summary>
    public interface IRivalUnit
    {
        /// <summary>Only read while <see cref="IsAlive"/> or <see cref="IsDown"/>; a destroyed unit can no longer report it.</summary>
        Vector3 Position { get; }

        /// <summary>True while the unit can fight; a downed unit is not alive in this sense.</summary>
        bool IsAlive { get; }

        /// <summary>True while the unit lies downed and bleeds out unless a teammate carries it home.</summary>
        bool IsDown { get; }

        /// <summary>True while an injury hampers it and does not heal on its own; it should rest in a house.</summary>
        bool IsSeriouslyInjured { get; }

        /// <summary>Picks up a downed teammate next to it and carries it; reaching an own house saves the teammate.</summary>
        ICasualtyCarrier Rescuer { get; }

        /// <summary>Share of the unit's hit points left, 0 to 1. Only read while <see cref="IsAlive"/>.</summary>
        float HealthFraction { get; }

        /// <summary>Move orders. A new move order takes a garrisoned unit out of its building first.</summary>
        IUnitOrders Orders { get; }

        LootCarrier Carrier { get; }

        /// <summary>The soldier's skill levels; null for a unit without a soldier record.</summary>
        SkillSet Skills { get; }

        /// <summary>True while the unit stands in a building's garrison slot.</summary>
        bool IsGarrisoned { get; }

        /// <summary>True while the unit stands in, or walks to, a slot of <paramref name="building"/>.</summary>
        bool IsBoundFor(GarrisonBuilding building);

        /// <summary>Walks to the building's entrance and takes a free slot, or waits at the door when it is full.</summary>
        void Garrison(GarrisonBuilding building);
    }
}

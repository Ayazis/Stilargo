using System;
using Stilargo.Core.Fog;
using Stilargo.Core.Garrison;
using Stilargo.Core.Orders;

namespace Stilargo.Gameplay.Garrison
{
    /// <summary>Dependencies a <see cref="GarrisonOccupant"/> needs, bundled to keep Construct small.</summary>
    public sealed class GarrisonOccupantSetup
    {
        public GarrisonOccupantSetup(GarrisonBonuses bonuses, IUnitOrders orders, VisibilityGrid visibilityGrid)
        {
            Bonuses = bonuses ?? throw new ArgumentNullException(nameof(bonuses));
            Orders = orders ?? throw new ArgumentNullException(nameof(orders));
            VisibilityGrid = visibilityGrid ?? throw new ArgumentNullException(nameof(visibilityGrid));
        }

        public GarrisonBonuses Bonuses { get; }

        public IUnitOrders Orders { get; }

        public VisibilityGrid VisibilityGrid { get; }

        /// <summary>What the building itself adds to the slot's bonus; none until <see cref="WithBuildingBonus"/>.</summary>
        public IBuildingBonus BuildingBonus { get; private set; }

        /// <summary>How much of the slot bonus the building lets the unit keep; the full bonus until <see cref="WithSlotBonusScale"/>.</summary>
        public ISlotBonusScale SlotBonusScale { get; private set; }

        /// <summary>Window fire arcs and switching; without it a garrisoned unit shoots all round and never changes slot.</summary>
        public GarrisonCombatSettings Windows { get; private set; }

        /// <summary>Keeps the soldier's feet on what is left of a ruin's roof; without it the body stays at the slot's height.</summary>
        public RooftopBody RooftopBody { get; private set; }

        public GarrisonOccupantSetup WithRooftopBody(RooftopBody body)
        {
            RooftopBody = body ?? throw new ArgumentNullException(nameof(body));
            return this;
        }

        public GarrisonOccupantSetup WithWindows(GarrisonCombatSettings windows)
        {
            Windows = windows ?? throw new ArgumentNullException(nameof(windows));
            return this;
        }

        public GarrisonOccupantSetup WithSlotBonusScale(ISlotBonusScale scale)
        {
            SlotBonusScale = scale ?? throw new ArgumentNullException(nameof(scale));
            return this;
        }

        public GarrisonOccupantSetup WithBuildingBonus(IBuildingBonus bonus)
        {
            BuildingBonus = bonus ?? throw new ArgumentNullException(nameof(bonus));
            return this;
        }
    }
}

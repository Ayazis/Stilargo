using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using Stilargo.Core.Orders;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>Everything a <see cref="CombatUnit"/> needs from the composition root.</summary>
    public sealed class CombatUnitSetup
    {
        public CombatUnitSetup(UnitCombat combat, SoldierVitals vitals, IReadOnlyList<ICombatTarget> enemies)
        {
            Combat = combat ?? throw new ArgumentNullException(nameof(combat));
            Vitals = vitals ?? throw new ArgumentNullException(nameof(vitals));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        }

        public UnitCombat Combat { get; }

        public SoldierVitals Vitals { get; }

        /// <summary>Live list the installer mutates as units die.</summary>
        public IReadOnlyList<ICombatTarget> Enemies { get; }

        /// <summary>The unit's move orders: the player's or the AI's.</summary>
        public IUnitOrders Orders { get; private set; }

        public CombatUnitSetup WithOrders(IUnitOrders orders)
        {
            Orders = orders ?? throw new ArgumentNullException(nameof(orders));
            return this;
        }
    }
}

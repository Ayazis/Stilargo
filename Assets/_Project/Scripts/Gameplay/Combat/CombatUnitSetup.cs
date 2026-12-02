using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using Stilargo.Core.Orders;
using Stilargo.Core.Soldiers;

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

        /// <summary>The soldier behind the unit; null until <see cref="WithSoldier"/> is called.</summary>
        public Soldier Soldier { get; private set; }

        /// <summary>How pinned down the unit is; a calm one until <see cref="WithSuppression"/> is called.</summary>
        public Suppression Suppression { get; private set; } = new Suppression(new SuppressionSettings());

        public CombatUnitSetup WithOrders(IUnitOrders orders)
        {
            Orders = orders ?? throw new ArgumentNullException(nameof(orders));
            return this;
        }

        public CombatUnitSetup WithSoldier(Soldier soldier)
        {
            Soldier = soldier ?? throw new ArgumentNullException(nameof(soldier));
            return this;
        }

        public CombatUnitSetup WithSuppression(Suppression suppression)
        {
            Suppression = suppression ?? throw new ArgumentNullException(nameof(suppression));
            return this;
        }
    }
}

using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Garrison
{
    /// <summary>
    /// Stands in for a building bonus that is set up later than the units: garrisons exist before the houses that
    /// can be owned, so units get this link first and it starts passing on the real bonus once <see cref="Use"/> ran.
    /// </summary>
    public sealed class BuildingBonusLink : IBuildingBonus
    {
        private IBuildingBonus _bonus;

        public void Use(IBuildingBonus bonus)
        {
            _bonus = bonus ?? throw new ArgumentNullException(nameof(bonus));
        }

        public PositionBonus BonusFor(GarrisonBuilding building)
        {
            return _bonus == null ? PositionBonus.None : _bonus.BonusFor(building);
        }
    }
}

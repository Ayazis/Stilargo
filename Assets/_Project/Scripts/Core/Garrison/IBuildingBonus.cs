using Stilargo.Core.Combat;

namespace Stilargo.Core.Garrison
{
    /// <summary>What a garrisoned unit gains from the building it is in, on top of its slot's bonus.</summary>
    public interface IBuildingBonus
    {
        PositionBonus BonusFor(GarrisonBuilding building);
    }
}

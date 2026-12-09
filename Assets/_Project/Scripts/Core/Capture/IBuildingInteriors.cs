using Stilargo.Core.Garrison;
using Stilargo.Core.Interiors;

namespace Stilargo.Core.Capture
{
    /// <summary>The floors and rooms inside each building, as searching and the building panel need them.</summary>
    public interface IBuildingInteriors
    {
        BuildingInterior InteriorOf(GarrisonBuilding building);

        int RoomCountOf(GarrisonBuilding building);
    }
}

using Stilargo.Core.Garrison;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// The rooms inside a building, as far as searching needs them. Phase 2 step 5 (building interiors) will provide
    /// the real rooms and floors; until then <see cref="PlaceholderInteriors"/> derives a room count from the plot.
    /// </summary>
    public interface IBuildingInteriors
    {
        int RoomCountOf(GarrisonBuilding building);
    }
}

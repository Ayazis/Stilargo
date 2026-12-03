using System;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// Stand-in room counts until building interiors exist: every storey has one room per
    /// <see cref="CaptureSettings.FloorCellsPerRoom"/> floor cells, at least one.
    /// </summary>
    public sealed class PlaceholderInteriors : IBuildingInteriors
    {
        private readonly CaptureSettings _settings;

        public PlaceholderInteriors(CaptureSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public int RoomCountOf(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            int floorCells = building.Plot.Area.Width * building.Plot.Area.Height;
            int roomsPerStorey = Math.Max(1, (int)Math.Ceiling(floorCells / (double)_settings.FloorCellsPerRoom));
            return roomsPerStorey * Math.Max(1, building.Plot.Storeys);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>
    /// How rotten the boards of one storey are from place to place: a few wet spots where rain came in, and sounder
    /// boards between them. Every house has its own.
    /// </summary>
    public sealed class FloorRot
    {
        private const int WetSpots = 3;
        private const float SoakedCells = 3f;
        private const float DryCells = 12f;
        private const float LeastRot = 0.12f;

        private readonly List<(float East, float North)> _wetSpots;

        public FloorRot(FloorLayout floor)
        {
            if (floor == null)
            {
                throw new ArgumentNullException(nameof(floor));
            }

            GridRect house = floor.Footprint;
            int number = floor.Rooms.Aggregate(floor.Index, (seen, room) => PlaceScatter.Number(PlaceScatter.Number(seen, room.Area.Min.X), room.Area.Min.Y));
            _wetSpots = Enumerable.Range(0, WetSpots)
                .Select(spot => PlaceScatter.Number(number, spot))
                .Select(spot => (house.Min.X + (PlaceScatter.Share(spot, 0) * house.Width), house.Min.Y + (PlaceScatter.Share(spot, 1) * house.Height)))
                .ToList();
            House = number;
        }

        /// <summary>A number of this storey of this house alone.</summary>
        public int House { get; }

        /// <summary>From nearly 0 for sound boards to 1 in the middle of a wet spot.</summary>
        public float At(FloorArea model)
        {
            double nearest = _wetSpots.Min(spot => Math.Sqrt(Math.Pow(spot.East - model.MiddleEast, 2) + Math.Pow(spot.North - model.MiddleNorth, 2)));
            float dry = Math.Min(1f, Math.Max(0f, ((float)nearest - SoakedCells) / (DryCells - SoakedCells)));
            return 1f - (dry * (1f - LeastRot));
        }
    }
}

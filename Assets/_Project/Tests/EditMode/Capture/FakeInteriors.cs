using System;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.Garrison;
using Stilargo.Core.Interiors;

namespace Stilargo.Tests.EditMode.Capture
{
    /// <summary>Every building has one ground floor of the same number of standard rooms, and an empty roof.</summary>
    public sealed class FakeInteriors : IBuildingInteriors
    {
        private static readonly RoomKind Standard = new RoomKind(RoomKind.DefaultId, RoomKind.DefaultId);

        private readonly int _rooms;

        public FakeInteriors(int rooms)
        {
            _rooms = rooms;
        }

        public BuildingInterior InteriorOf(GarrisonBuilding building)
        {
            var names = new FloorNames();
            var rooms = Enumerable.Range(0, _rooms).Select(_ => new InteriorRoom(Standard)).ToList();
            return new BuildingInterior(new[]
            {
                new InteriorFloor(names.LabelFor(FloorKind.Ground, 0), rooms, Array.Empty<GarrisonSlot>()),
                new InteriorFloor(names.LabelFor(FloorKind.Roof, 1), Array.Empty<InteriorRoom>(), Array.Empty<GarrisonSlot>())
            });
        }

        public int RoomCountOf(GarrisonBuilding building)
        {
            return _rooms;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class RoomSearchLinesTests
    {
        private readonly RoomSearchLines _lines = new RoomSearchLines(new RoomSearchText());

        [Test]
        public void Describe_OneLinePerFloorWithRooms_RoofLeftOut()
        {
            BuildingInterior interior = Interior(new[] { "Hall", "Kitchen" }, new[] { "Stairs" });

            IReadOnlyList<string> lines = _lines.Describe(new BuildingSearch(3), interior);

            CollectionAssert.AreEqual(new[] { "Ground: Hall - · Kitchen -", "Floor 1: Stairs -" }, lines);
        }

        [Test]
        public void Describe_MarksSearchedRoomsAndTheOneInProgress_AcrossFloors()
        {
            var search = new BuildingSearch(3);
            search.Advance(2.5f);

            IReadOnlyList<string> lines = _lines.Describe(search, Interior(new[] { "Hall", "Kitchen" }, new[] { "Stairs" }));

            CollectionAssert.AreEqual(new[] { "Ground: Hall done · Kitchen done", "Floor 1: Stairs 50%" }, lines);
        }

        [Test]
        public void Describe_UsesConfiguredWording()
        {
            var text = new RoomSearchText().WithStates("ok", "?").WithFormats("[{0}] {1}", "{1}{0}", ", ");

            IReadOnlyList<string> lines = new RoomSearchLines(text).Describe(new BuildingSearch(2), Interior(new[] { "A", "B" }));

            Assert.AreEqual("[Ground] ?A, ?B", lines[0]);
        }

        [Test]
        public void Describe_SearchAndInteriorDisagree_Throws()
        {
            Assert.Throws<ArgumentException>(() => _lines.Describe(new BuildingSearch(5), Interior(new[] { "Hall" })));
        }

        private static BuildingInterior Interior(params string[][] roomNamesPerFloor)
        {
            var names = new FloorNames();
            var floors = roomNamesPerFloor
                .Select((rooms, storey) => new InteriorFloor(
                    names.LabelFor(storey == 0 ? FloorKind.Ground : FloorKind.Upper, storey),
                    rooms.Select(name => new InteriorRoom(new RoomKind(name, name))).ToList(),
                    Array.Empty<GarrisonSlot>()))
                .Append(new InteriorFloor(names.LabelFor(FloorKind.Roof, 1), Array.Empty<InteriorRoom>(), Array.Empty<GarrisonSlot>()))
                .ToList();
            return new BuildingInterior(floors);
        }
    }
}

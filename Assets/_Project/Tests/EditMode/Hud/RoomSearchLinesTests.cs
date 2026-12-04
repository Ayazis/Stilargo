using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class RoomSearchLinesTests
    {
        [Test]
        public void Describe_SplitsRoomsEvenlyOverFloors()
        {
            IReadOnlyList<string> lines = RoomSearchLines.Describe(new BuildingSearch(6), 2);

            CollectionAssert.AreEqual(new[] { "Floor 1: - · - · -", "Floor 2: - · - · -" }, lines);
        }

        [Test]
        public void Describe_MarksSearchedRoomsAndTheOneInProgress()
        {
            var search = new BuildingSearch(4);
            search.Advance(1.5f);

            IReadOnlyList<string> lines = RoomSearchLines.Describe(search, 1);

            Assert.AreEqual("Floor 1: done · 50% · - · -", lines[0]);
        }

        [Test]
        public void Describe_UnevenRooms_LastFloorHasFewer()
        {
            IReadOnlyList<string> lines = RoomSearchLines.Describe(new BuildingSearch(5), 2);

            CollectionAssert.AreEqual(new[] { "Floor 1: - · - · -", "Floor 2: - · -" }, lines);
        }

        [Test]
        public void Describe_Complete_AllDone()
        {
            var search = new BuildingSearch(2);
            search.Advance(2f);

            Assert.AreEqual("Floor 1: done · done", RoomSearchLines.Describe(search, 1)[0]);
        }

        [Test]
        public void Describe_NoFloors_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomSearchLines.Describe(new BuildingSearch(2), 0));
        }
    }
}

using System;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hud;
using Stilargo.Core.Fortification;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Capture
{
    public sealed class CaptureSettingsTests
    {
        [Test]
        public void Settings_Invalid_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CaptureSettings().WithSearch(0f, 0.5f, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CaptureSettings().WithSearch(8f, -1f, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CaptureSettings().WithSearch(8f, 0.5f, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CaptureSettings().WithFloorCellsPerRoom(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CaptureSettings().WithLoot(1.5f, 10, 40));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CaptureSettings().WithLoot(0.3f, 40, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CaptureSettings().WithStreetLootCacheShare(-0.1f));
        }

        [Test]
        public void StreetCachesOutOf_KeepsTheShare()
        {
            Assert.AreEqual(6, new CaptureSettings().StreetCachesOutOf(12));
            Assert.AreEqual(0, new CaptureSettings().WithStreetLootCacheShare(0f).StreetCachesOutOf(12));
        }

        [Test]
        public void PlaceholderInteriors_RoomsPerStoreyFromFloorArea()
        {
            var building = new GarrisonBuilding(new Plot(new GridRect(new GridPosition(0, 0), 2, 3), 2), Array.Empty<GarrisonSlot>(), System.Numerics.Vector3.Zero);

            // 6 floor cells / 4 per room = 2 rooms (rounded up) on each of 2 storeys.
            Assert.AreEqual(4, new PlaceholderInteriors(new CaptureSettings()).RoomCountOf(building));
        }

        [Test]
        public void BuildingSearch_FinishesRoomsAndStopsAtTheLast()
        {
            var search = new BuildingSearch(2);

            Assert.AreEqual(1, search.Advance(1.5f));
            Assert.AreEqual(1, search.Advance(5f));
            Assert.IsTrue(search.IsComplete);
            Assert.AreEqual(1f, search.Fraction);
            Assert.Throws<ArgumentOutOfRangeException>(() => new BuildingSearch(0));
        }

        [Test]
        public void RoomLoot_RollsChanceThenValue()
        {
            var settings = new CaptureSettings().WithLoot(0.3f, 10, 40);

            Assert.AreEqual(0, new RoomLoot(settings, new FakeRandomSource(0.5f)).Roll());
            Assert.AreEqual(10, new RoomLoot(settings, new FakeRandomSource(0f)).Roll());
            Assert.AreEqual(40, new RoomLoot(settings, new FakeRandomSource(0.1f, 0.1f, 0.999f)).Roll());
        }

        [Test]
        public void CaptureReport_DescribesSearchProgress()
        {
            GarrisonBuilding building = FortificationTestHouse.CreateBuilding();
            var capture = new BuildingCapture(new CaptureSettings().WithSearch(10f, 0.5f, 3), new FakeInteriors(4), new FakeOccupantTeams());
            capture.Track(new[] { building });
            var report = new CaptureReport(capture);
            StringAssert.StartsWith("Unknown. Garrison units", report.Describe(building, Team.Blue));

            building.TryOccupy(new FakeOccupant(Team.Blue), out _);
            capture.Tick(15f);
            Assert.AreEqual("Occupied. Searched 1 / 4 rooms (38%).", report.Describe(building, Team.Blue));

            building.TryOccupy(new FakeOccupant(Team.Red), out _);
            StringAssert.Contains("Enemies inside", report.Describe(building, Team.Blue));
        }
    }
}

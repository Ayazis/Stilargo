using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hud;
using Stilargo.Core.Intel;
using Stilargo.Core.Selection;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Capture;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Territory;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class BuildingReportTests
    {
        private const int Rooms = 4;

        private TerritoryTestTown _town;
        private BuildingSelection _selection;
        private BuildingReport _report;

        [SetUp]
        public void SetUp()
        {
            _town = new TerritoryTestTown();
            var buildings = new List<GarrisonBuilding> { _town.West1, _town.West2, _town.Middle, _town.East, _town.North, _town.Farm };
            BuildingCapture capture = new BuildingCapture(new CaptureSettings(), new FakeInteriors(Rooms), new FakeOccupantTeams())
                .Track(buildings)
                .WatchLedger(_town.Ledger);
            _selection = new BuildingSelection();
            var target = new ClaimTarget(_town.Blue, new ClaimCandidatePicker(buildings), _selection);
            var settings = new TerritorySettings();
            var perks = new LandmarkPerks(new LandmarkHoldings(_town.Ledger), settings.Landmarks);
            var territory = new TerritoryReport(_town.Map, new TerritoryEffects(_town.Map, settings, perks), settings);
            _report = new BuildingReport(target, capture, territory);
        }

        [Test]
        public void HasBuilding_NothingSelectedOrGarrisoned_IsFalse()
        {
            Assert.IsFalse(_report.HasBuilding);
        }

        [Test]
        public void StatusText_ShowsStatusFloorsAndRooms()
        {
            _selection.Select(_town.West1);

            Assert.AreEqual("Status: Unknown · 1 floor(s) · 4 room(s)", _report.StatusText());
        }

        [Test]
        public void RoomLines_ListEveryRoom()
        {
            _selection.Select(_town.West1);

            CollectionAssert.AreEqual(new[] { "Ground: Room - · Room - · Room - · Room -" }, _report.RoomLines());
        }

        [Test]
        public void TerritoryLines_OwnHouse_ShowsTheConnection()
        {
            _town.Claim(_town.Blue, _town.West1);
            _selection.Select(_town.West1);

            IReadOnlyList<string> lines = _report.TerritoryLines();

            Assert.AreEqual("Block: you own 1 of 2", lines[0]);
            CollectionAssert.Contains(lines, TerritoryReport.Connected);
        }

        [Test]
        public void TerritoryLines_UnclaimedWithoutIntel_CountsAsFree()
        {
            _selection.Select(_town.West1);

            CollectionAssert.Contains(_report.TerritoryLines(), "Corner: income ×1.25");
        }

        [Test]
        public void TerritoryLines_OwnerNotYetKnown_ShowsOnlyWhatIsVisibleFromOutside()
        {
            var intel = new OwnershipIntel(Team.Blue, new IntelSettings(), new FakeVisibilityQuery()).Track(_town.Ledger, new[] { _town.West1 });
            _report.WithOwnershipIntel(intel);
            _selection.Select(_town.West1);

            CollectionAssert.AreEqual(new[] { "Block: you own 0 of 2" }, _report.TerritoryLines());
        }
    }
}

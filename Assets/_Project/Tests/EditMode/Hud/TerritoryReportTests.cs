using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hud;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Territory;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class TerritoryReportTests
    {
        private TerritoryTestTown _town;
        private TerritoryReport _report;

        [SetUp]
        public void SetUp()
        {
            _town = new TerritoryTestTown();
            var settings = new TerritorySettings();
            var perks = new LandmarkPerks(new LandmarkHoldings(_town.Ledger), settings.Landmarks);
            _report = new TerritoryReport(_town.Map, new TerritoryEffects(_town.Map, settings, perks), settings);
        }

        [Test]
        public void OtherBuilding_ShowsOnlyTheBlock()
        {
            IReadOnlyList<string> lines = _report.OtherBuildingLines(_town.West1, Team.Blue);

            CollectionAssert.AreEqual(new[] { "Block: you own 0 of 2" }, lines);
        }

        [Test]
        public void FreeBuilding_AddsCorner()
        {
            IReadOnlyList<string> lines = _report.FreeBuildingLines(_town.West1, Team.Blue);

            CollectionAssert.AreEqual(new[] { "Block: you own 0 of 2", "Corner: income ×1.25" }, lines);
        }

        [Test]
        public void FreeLandmark_ShowsItsPerk()
        {
            IReadOnlyList<string> lines = _report.FreeBuildingLines(_town.North, Team.Blue);

            CollectionAssert.Contains(lines, "Landmark: Church (+5% income on all your houses, garrison sight +4 m)");
        }

        [Test]
        public void BlockCount_CountsOnlyTheTeamsBuildings()
        {
            _town.Claim(_town.Red, _town.West2);

            Assert.AreEqual("Block: you own 0 of 2", _report.OtherBuildingLines(_town.West1, Team.Blue)[0]);
            Assert.AreEqual("Block: you own 1 of 2", _report.OtherBuildingLines(_town.West1, Team.Red)[0]);
        }

        [Test]
        public void OwnHouse_InAFullBlock_ShowsBonusConnectionAndIncome()
        {
            ClaimedHouse house = _town.Claim(_town.Blue, _town.Middle);

            IReadOnlyList<string> lines = _report.OwnHouseLines(house, Team.Blue);

            CollectionAssert.AreEqual(
                new[]
                {
                    "Block: fully yours (damage ×0.75, sight +6 m, income +15%)",
                    "Corner: income ×1.25",
                    TerritoryReport.Connected,
                    "Income here: ×1.44",
                },
                lines);
        }

        [Test]
        public void OwnHouse_CutOff_SaysSo()
        {
            _town.Claim(_town.Blue, _town.Middle);
            ClaimedHouse farm = _town.Claim(_town.Blue, _town.Farm);

            IReadOnlyList<string> lines = _report.OwnHouseLines(farm, Team.Blue);

            Assert.AreEqual(TerritoryReport.LoneBuilding, lines[0]);
            CollectionAssert.Contains(lines, "Cut off from your base: income ×0.5, no fortifying");
        }
    }
}

using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City.CanalTown;
using Stilargo.Editor.World;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City.CanalTown
{
    public sealed class FerryTests
    {
        private const float QuaySegmentMetres = 8f;
        private const float CrossingSeconds = 10f;
        private const float BoardingSeconds = 1f;
        private const float TripSeconds = BoardingSeconds + CrossingSeconds;

        private static Ferry<string> Shuttle()
        {
            return new Ferry<string>(new FerrySettings
            {
                Capacity = 2,
                CrossingSeconds = CrossingSeconds,
                BoardingSeconds = BoardingSeconds,
            });
        }

        [Test]
        public void RidersWaitForBoardingAndTheFullCrossing()
        {
            var boat = Shuttle();
            boat.Join("first", CanalBank.North);
            Assert.IsEmpty(boat.Tick(0.5f));
            Assert.IsFalse(boat.IsSailing);
            boat.Join("second", CanalBank.North);
            Assert.IsEmpty(boat.Tick(0.5f + CrossingSeconds / 2));
            Assert.IsTrue(boat.IsSailing);
            Assert.AreEqual(0.5f, boat.Progress);
            CollectionAssert.AreEqual(new[] { "first", "second" }, boat.Tick(CrossingSeconds / 2));
            Assert.AreEqual(CanalBank.South, boat.Departure);
            Assert.IsEmpty(boat.Passengers);
            Assert.IsEmpty(boat.Tick(TripSeconds));
            Assert.IsFalse(boat.IsSailing);
        }

        [Test]
        public void ACallFromTheOtherBankBringsAnEmptyBoatThenTakesTheRivalAcross()
        {
            var boat = Shuttle();
            boat.Join("rival", CanalBank.South);
            Assert.IsEmpty(boat.Tick(TripSeconds));
            Assert.AreEqual(CanalBank.South, boat.Departure);
            CollectionAssert.AreEqual(new[] { "rival" }, boat.Tick(TripSeconds));
            Assert.AreEqual(CanalBank.North, boat.Departure);
        }

        [Test]
        public void OverflowWaitsForAnotherTripAndDuplicateOrdersUseOneSeat()
        {
            var boat = Shuttle();
            boat.Join("one", CanalBank.North);
            boat.Join("one", CanalBank.North);
            boat.Join("two", CanalBank.North);
            boat.Join("three", CanalBank.North);
            boat.Join("rival", CanalBank.South);
            CollectionAssert.AreEqual(new[] { "one", "two" }, boat.Tick(TripSeconds));
            CollectionAssert.AreEqual(new[] { "rival" }, boat.Tick(TripSeconds));
            CollectionAssert.AreEqual(new[] { "three" }, boat.Tick(TripSeconds));
        }

        [Test]
        public void CancelledAndDownedRidersDoNotArriveAndLatecomersCannotBoardInTransit()
        {
            var boat = Shuttle();
            boat.Join("cancel", CanalBank.North);
            boat.Join("wounded", CanalBank.North);
            boat.Remove("cancel");
            boat.Tick(BoardingSeconds);
            boat.Remove("wounded");
            boat.Join("late", CanalBank.North);
            Assert.IsEmpty(boat.Tick(CrossingSeconds));
            Assert.IsEmpty(boat.Tick(TripSeconds));
            CollectionAssert.AreEqual(new[] { "late" }, boat.Tick(TripSeconds));
        }

        [Test]
        public void ConfiguredFerriesLinkRoadsOnEachQuay()
        {
            var settings = TownConfig.Load().CanalTown;
            settings.Ferries.LandingShares = new[] { 0.25f, 0.75f };
            var town = new CanalTownGenerator(0, settings).Generate();
            Canal canal = town.Canal;
            float cellSize = town.Layout.CellSize;
            var centres = canal.Ferries.LandingCentres(canal, cellSize, QuaySegmentMetres);
            Assert.IsNotEmpty(centres);
            Assert.AreEqual(canal.Ferries.LandingShares.Length, centres.Count);
            foreach (float x in centres)
            {
                Assert.IsTrue(town.Layout.IsRoadAt(x, (canal.Water.Min.Y - 0.5f) * cellSize));
                Assert.IsTrue(town.Layout.IsRoadAt(x, (canal.Water.YMax + 0.5f) * cellSize));
            }
        }

        [Test]
        public void LandingsNeverOverlapABridgeOrDuplicateASegment()
        {
            var town = new CanalTownGenerator(0, new CanalTownSettings { BridgeCount = 3 }).Generate();
            Canal canal = town.Canal;
            float share = (canal.Bridges.First() + 1f - canal.Water.Min.X) / canal.Water.Width;
            var settings = new FerrySettings { LandingShares = new[] { share, 0.05f, 0.05f } };
            Assert.AreEqual(1, settings.LandingCentres(canal, town.Layout.CellSize, QuaySegmentMetres).Count);
        }

        [Test]
        public void NavMeshRoutesHumansAcrossTheCanalInBothDirectionsAndKeepsMutantsOut()
        {
            FerryNavMeshCheck.Check(TownConfig.Load().CanalTown);
        }

        [Test]
        public void ShippedTownHasNoAutomaticFerryLandings()
        {
            Assert.IsEmpty(TownConfig.Load().CanalTown.Ferries.LandingShares);
        }

        [Test]
        public void LandingsMustLieInsideTheQuay()
        {
            var settings = new FerrySettings { LandingShares = new[] { 1f } };
            Assert.Throws<ArgumentException>(settings.Validate);
        }

        [TestCase(0, 1, 0)]
        [TestCase(4, 1, 0)]
        [TestCase(1, 0, 0)]
        [TestCase(1, 1, -1)]
        public void RejectsUnusableFerrySettings(int seats, float crossing, float boarding)
        {
            var settings = new FerrySettings
            {
                Capacity = seats,
                CrossingSeconds = crossing,
                BoardingSeconds = boarding,
            };
            Assert.Throws<ArgumentException>(settings.Validate);
        }
    }
}

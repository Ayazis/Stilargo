using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class DoorTests
    {
        private static readonly DoorSettings Settings = new DoorSettings().WithStrength(40f, 100f).WithBarricading(2, 8f, 4f).WithBarricadesBreaking(true);

        [Test]
        public void OutsideDoorsStartAsConfiguredAndInsideDoorsStandOpenUntilShut()
        {
            HouseDoors doors = DoorTestKit.Doors();
            Assert.AreEqual(DoorState.Closed, DoorTestKit.Front(doors).State);
            Assert.AreEqual(DoorState.Open, DoorTestKit.Inside(doors).State);
            Assert.IsTrue(DoorTestKit.Front(doors).IsOutside);

            HouseDoors open = DoorTestKit.Doors(new DoorSettings().WithOutsideDoorsStart(DoorState.Open));
            Assert.AreEqual(DoorState.Open, DoorTestKit.Front(open).State);
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithOutsideDoorsStart(DoorState.Broken));
        }

        [TestCase(0f, 0)]
        [TestCase(0.8f, 4)]
        [TestCase(1f, 5)]
        public void TheConfiguredShareOfTheInsideDoorsIsShut(float share, int expectedShut)
        {
            HouseDoors doors = DoorTestKit.DoorsWithInsideDoors(5, new DoorSettings().WithInsideDoorsStartClosed(share));

            doors.ShutInsideDoors(new SystemRandomSource(1));

            Assert.AreEqual(expectedShut, doors.All.Count(door => !door.IsOutside && door.IsShut));
        }

        [Test]
        public void ShuttingInsideDoorsLeavesOutsideDoorsAlone()
        {
            HouseDoors doors = DoorTestKit.Doors(new DoorSettings().WithOutsideDoorsStart(DoorState.Open).WithInsideDoorsStartClosed(1f));

            doors.ShutInsideDoors(new SystemRandomSource(1));

            Assert.AreEqual(DoorState.Open, DoorTestKit.Front(doors).State);
            Assert.AreEqual(DoorState.Closed, DoorTestKit.Inside(doors).State);
            Assert.Throws<ArgumentNullException>(() => doors.ShutInsideDoors(null));
        }

        [Test]
        public void ShutDoorBlocksSightLikeAWallAndOpeningItClearsIt()
        {
            HouseDoors doors = DoorTestKit.Doors();
            var sight = new InteriorSight(DoorTestKit.Layout(), new StartHouseSettings().WithGrid(1f, 3.5f), new WorldPoint(0f, 0f)).WithDoors(doors);
            var west = new WorldPoint(2.5f, 2.5f);
            var east = new WorldPoint(5.5f, 2.5f);
            Door inside = DoorTestKit.Inside(doors);
            Assert.IsTrue(sight.IsClear(west, east));

            inside.TryClose();
            Assert.IsFalse(sight.IsClear(west, east));
            Assert.IsFalse(sight.IsClear(new WorldPoint(1.5f, 1.5f), new WorldPoint(1.5f, -2f)), "The shut front door hides the street.");

            inside.TryOpen();
            Assert.IsTrue(sight.IsClear(west, east));
        }

        [Test]
        public void BlowsBreakAShutDoorForGood()
        {
            Door door = DoorTestKit.Inside(DoorTestKit.Doors(Settings));
            door.Bash(10f);
            Assert.AreEqual(40f, door.Health, "An open door takes no blows.");

            door.TryClose();
            door.Bash(30f);
            Assert.AreEqual(DoorState.Closed, door.State);
            Assert.AreEqual(0.25f, door.HealthFraction, 1e-4f);
            door.Bash(10f);
            Assert.AreEqual(DoorState.Broken, door.State);
            Assert.IsFalse(door.IsShut);
            Assert.IsFalse(door.TryClose());
            Assert.IsFalse(door.TryOpen());
        }

        [Test]
        public void OnlyAShutOutsideDoorTakesABarricadeWhichTakesBlowsFirstAndKeepsItShut()
        {
            HouseDoors doors = DoorTestKit.Doors(Settings);
            Door inside = DoorTestKit.Inside(doors);
            inside.TryClose();
            Assert.IsFalse(inside.CanBarricade);
            Door front = DoorTestKit.Front(doors);
            front.TryOpen();
            Assert.IsFalse(front.CanBarricade);
            front.TryClose();

            front.Barricade();
            Assert.IsFalse(front.CanOpen);
            Assert.IsFalse(front.TryOpen());
            Assert.Throws<InvalidOperationException>(front.Barricade);
            front.Bash(120f);
            Assert.IsFalse(front.IsBarricaded);
            Assert.AreEqual(20f, front.Health, 1e-4f, "What the barricade can't hold lands on the door.");
        }

        [Test]
        public void ABarricadeThatCannotBreakTakesNoDamageAndNeitherDoesTheDoor()
        {
            Door front = DoorTestKit.Front(DoorTestKit.Doors(new DoorSettings().WithStrength(40f, 100f)));
            front.Barricade();

            front.Bash(10000f);

            Assert.IsTrue(front.IsImpenetrable);
            Assert.IsTrue(front.IsBarricaded);
            Assert.AreEqual(1f, front.BarricadeFraction, 1e-4f);
            Assert.AreEqual(40f, front.Health, 1e-4f);
            Assert.AreEqual(DoorState.Closed, front.State);
        }

        [Test]
        public void TearingDownGivesBackOnlyTheWholePlanks()
        {
            Door front = DoorTestKit.Front(DoorTestKit.Doors(Settings));
            front.Barricade();
            Assert.AreEqual(2, front.TearDownBarricade());
            Assert.IsTrue(front.CanOpen);

            front.Barricade();
            front.Bash(1f);
            Assert.AreEqual(1, front.TearDownBarricade());
            Assert.Throws<InvalidOperationException>(() => front.TearDownBarricade());
        }

        [Test]
        public void DoorSettingsRejectNonsense()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithStrength(0f, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithBarricading(0, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPlankChance(1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithInsideDoorsStartClosed(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithInsideDoorsStartClosed(1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithBashNoise(10f, float.PositiveInfinity));
        }
    }
}

using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Garrison;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Garrison
{
    public sealed class WindowFightingTests
    {
        private const float ArcDegrees = 160f;
        private const float CooldownSeconds = 2f;
        private const float FarMetres = 20f;
        private const float TargetHealth = 100f;

        private readonly GarrisonCombatSettings _settings = new GarrisonCombatSettings().WithWindows(ArcDegrees, CooldownSeconds);

        private static GarrisonSlot Window(Vector3 position, Vector3 facing)
        {
            return new GarrisonSlot(GarrisonSlotKind.Window, 0, new GarrisonSlotPose(position, facing));
        }

        private static GarrisonSlot Roof()
        {
            return new GarrisonSlot(GarrisonSlotKind.Roof, 1, new GarrisonSlotPose(new Vector3(0f, 3f, 0f), -Vector3.UnitZ));
        }

        private static GarrisonBuilding BuildingWith(params GarrisonSlot[] slots)
        {
            return new GarrisonBuilding(GarrisonTestCity.StreetPlot, slots, Vector3.Zero);
        }

        [Test]
        public void FireArc_ACoversWhatIsInFrontOfItsWall()
        {
            var arc = new FireArc(_settings);

            Assert.IsTrue(arc.Covers(Window(Vector3.Zero, -Vector3.UnitZ), new Vector3(3f, 0f, -FarMetres)));
        }

        [Test]
        public void FireArc_AWindowDoesNotCoverWhatIsBehindTheBuilding()
        {
            var arc = new FireArc(_settings);

            Assert.IsFalse(arc.Covers(Window(Vector3.Zero, -Vector3.UnitZ), new Vector3(0f, 0f, FarMetres)));
        }

        [Test]
        public void FireArc_ARoofCoversAllRound()
        {
            var arc = new FireArc(_settings);

            Assert.IsTrue(arc.Covers(Roof(), new Vector3(0f, 0f, FarMetres)));
        }

        [Test]
        public void WindowFireFilter_HidesEnemiesOutsideTheArcOnlyWhileGarrisoned()
        {
            var seat = new FakeGarrisonSeat();
            var filter = new WindowFireFilter(seat, new FireArc(_settings));
            var behind = new FakeCombatTarget(new Vector3(0f, 0f, FarMetres), TargetHealth);

            Assert.IsTrue(filter.Allows(Vector3.Zero, behind));
            seat.CurrentSlot = Window(Vector3.Zero, -Vector3.UnitZ);
            Assert.IsFalse(filter.Allows(Vector3.Zero, behind));
        }

        [Test]
        public void WindowSwitcher_MovesToAFreeWindowFacingTheThreat()
        {
            GarrisonSlot south = Window(Vector3.Zero, -Vector3.UnitZ);
            GarrisonSlot north = Window(new Vector3(0f, 0f, 4f), Vector3.UnitZ);
            GarrisonBuilding building = BuildingWith(south, north);
            var switcher = new WindowSwitcher(_settings, new FireArc(_settings));

            Assert.IsTrue(switcher.TryPick(building, south, new Vector3(0f, 0f, FarMetres), out GarrisonSlot better));
            Assert.AreSame(north, better);
        }

        [Test]
        public void WindowSwitcher_StaysWhenTheThreatIsAlreadyCovered()
        {
            GarrisonSlot south = Window(Vector3.Zero, -Vector3.UnitZ);
            GarrisonBuilding building = BuildingWith(south, Window(new Vector3(0f, 0f, 4f), Vector3.UnitZ));
            var switcher = new WindowSwitcher(_settings, new FireArc(_settings));

            Assert.IsFalse(switcher.TryPick(building, south, new Vector3(0f, 0f, -FarMetres), out _));
        }

        [Test]
        public void WindowSwitcher_IgnoresWindowsSomeoneElseHolds()
        {
            GarrisonSlot south = Window(Vector3.Zero, -Vector3.UnitZ);
            GarrisonSlot north = Window(new Vector3(0f, 0f, 4f), Vector3.UnitZ);
            GarrisonBuilding building = BuildingWith(south, north);
            building.TryOccupy(new object(), out _);
            building.TryOccupy(new object(), out _);
            var switcher = new WindowSwitcher(_settings, new FireArc(_settings));

            Assert.IsFalse(switcher.TryPick(building, south, new Vector3(0f, 0f, FarMetres), out _));
        }

        [Test]
        public void WindowSwitcher_WaitsOutItsCooldownAfterAMove()
        {
            GarrisonSlot south = Window(Vector3.Zero, -Vector3.UnitZ);
            GarrisonSlot north = Window(new Vector3(0f, 0f, 4f), Vector3.UnitZ);
            GarrisonBuilding building = BuildingWith(south, north);
            var switcher = new WindowSwitcher(_settings, new FireArc(_settings));
            switcher.TryPick(building, south, new Vector3(0f, 0f, FarMetres), out _);

            Assert.IsFalse(switcher.TryPick(building, north, new Vector3(0f, 0f, -FarMetres), out _));
            switcher.Tick(CooldownSeconds);
            Assert.IsTrue(switcher.TryPick(building, north, new Vector3(0f, 0f, -FarMetres), out _));
        }

        [Test]
        public void TryMove_HandsTheOccupantTheNewSlotAndFreesTheOld()
        {
            GarrisonSlot south = Window(Vector3.Zero, -Vector3.UnitZ);
            GarrisonSlot north = Window(new Vector3(0f, 0f, 4f), Vector3.UnitZ);
            GarrisonBuilding building = BuildingWith(south, north);
            var unit = new object();
            building.TryOccupy(unit, out _);

            Assert.IsTrue(building.TryMove(unit, north));
            Assert.IsFalse(south.IsOccupied);
            Assert.AreSame(unit, north.Occupant);
        }

        [Test]
        public void TryMove_FailsForATakenSlot()
        {
            GarrisonSlot south = Window(Vector3.Zero, -Vector3.UnitZ);
            GarrisonSlot north = Window(new Vector3(0f, 0f, 4f), Vector3.UnitZ);
            GarrisonBuilding building = BuildingWith(south, north);
            var unit = new object();
            building.TryOccupy(unit, out _);
            building.TryOccupy(new object(), out _);

            Assert.IsFalse(building.TryMove(unit, north));
            Assert.AreSame(unit, south.Occupant);
        }

        [Test]
        public void Settings_RejectAZeroArc()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GarrisonCombatSettings().WithWindows(0f, CooldownSeconds));
        }
    }
}

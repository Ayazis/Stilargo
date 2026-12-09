using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Garrison;
using Stilargo.Core.Interiors;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class InteriorPlannerTests
    {
        private InteriorPlanner _planner;

        [SetUp]
        public void SetUp()
        {
            _planner = new InteriorPlanner(InteriorTestKit.Settings());
        }

        [Test]
        public void Plan_RoomsPerFloorFromFloorArea_FloorsFromGroundUpThenRoof()
        {
            // 2x3 = 6 cells, 4 cells per room: 2 rooms on each of 2 storeys.
            BuildingInterior interior = _planner.Plan(InteriorTestKit.Building(InteriorTestKit.Plot(2, 3, 2)));

            CollectionAssert.AreEqual(new[] { "Ground", "Floor 1", "Roof" }, interior.Floors.Select(floor => floor.Name));
            CollectionAssert.AreEqual(new[] { 2, 2, 0 }, interior.Floors.Select(floor => floor.Rooms.Count));
            Assert.AreEqual(4, interior.RoomCount);
        }

        [Test]
        public void Plan_LargeFloor_CappedAtMaxRooms()
        {
            BuildingInterior interior = _planner.Plan(InteriorTestKit.Building(InteriorTestKit.Plot(6, 6, 1)));

            Assert.AreEqual(InteriorSettings.DefaultMaxRoomsPerFloor, interior.Floors[0].Rooms.Count);
        }

        [Test]
        public void Plan_TemplateNamesFirstRoomsThenFills_InSearchOrder()
        {
            BuildingInterior interior = _planner.Plan(InteriorTestKit.Building(InteriorTestKit.Plot(3, 4, 2)));

            CollectionAssert.AreEqual(
                new[] { "Hall", "LivingRoom", "LivingRoom", "Stairwell", "Bedroom", "Bedroom" },
                interior.Rooms.Select(room => room.Kind.Id));
        }

        [Test]
        public void Plan_StyleWithAttic_AddsOneAtticRoomBelowTheRoof()
        {
            Plot plot = InteriorTestKit.Plot(2, 2, 1).Styled(HouseStyle.Detached, Facing.South);

            BuildingInterior interior = _planner.Plan(InteriorTestKit.Building(plot));

            CollectionAssert.AreEqual(new[] { "Ground", "Attic", "Roof" }, interior.Floors.Select(floor => floor.Name));
            Assert.AreEqual("Attic", interior.Floors[1].Rooms.Single().Kind.Id);
        }

        [Test]
        public void Plan_StyleWithoutTemplate_UsesDefault()
        {
            Plot plot = InteriorTestKit.Plot(2, 2, 1).Styled(HouseStyle.Workshop, Facing.South);

            Assert.AreEqual("Hall", _planner.Plan(InteriorTestKit.Building(plot)).Rooms[0].Kind.Id);
        }

        [Test]
        public void Plan_Church_UsesLandmarkTemplateAndCapsTowerFloors()
        {
            Plot church = InteriorTestKit.Plot(2, 2, 2).UsedFor(new PlotUseRule(PlotUse.Church, 1, PlotPlacement.Largest).WithHeight(2, 6));

            BuildingInterior interior = _planner.Plan(InteriorTestKit.Building(church));

            CollectionAssert.AreEqual(new[] { "Ground", "Floor 1", "Tower 1", "Tower 2", "Roof" }, interior.Floors.Select(floor => floor.Name));
            Assert.AreEqual("Nave", interior.Rooms[0].Kind.Id);
            Assert.AreEqual("Belfry", interior.Floors[2].Rooms.Single().Kind.Id);
        }

        [Test]
        public void Plan_WindowSlotsShareOutOverTheirStoreysRooms_RoofSlotsOnTheRoof()
        {
            GarrisonSlot roof = InteriorTestKit.Roof(2);
            GarrisonSlot[] ground = { InteriorTestKit.Window(0), InteriorTestKit.Window(0), InteriorTestKit.Window(0), InteriorTestKit.Window(0) };
            GarrisonSlot upper = InteriorTestKit.Window(1);
            GarrisonBuilding building = InteriorTestKit.Building(InteriorTestKit.Plot(2, 3, 2), roof, ground[0], ground[1], ground[2], ground[3], upper);

            BuildingInterior interior = _planner.Plan(building);

            CollectionAssert.AreEqual(new[] { ground[0], ground[1] }, interior.Floors[0].Rooms[0].Slots);
            CollectionAssert.AreEqual(new[] { ground[2], ground[3] }, interior.Floors[0].Rooms[1].Slots);
            CollectionAssert.AreEqual(new[] { upper }, interior.Floors[1].Rooms[0].Slots);
            Assert.IsTrue(interior.TryGetFloorOf(roof, out InteriorFloor roofFloor));
            Assert.AreEqual(FloorKind.Roof, roofFloor.Kind);
            Assert.IsFalse(interior.TryGetRoomOf(roof, out _));
            Assert.IsTrue(interior.TryGetRoomOf(upper, out InteriorRoom room));
            Assert.AreEqual("Stairwell", room.Kind.Id);
        }
    }
}

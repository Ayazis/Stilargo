using System;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class StartHouseRulesTests
    {
        // The seed in World.prefab; the shipped town must have room for the start house.
        private const int WorldSeed = 0;

        [Test]
        public void CutawayView_FloorAt_RoundsStandingHeightsToTheirFloor()
        {
            Assert.AreEqual(0, CutawayView.FloorAt(0.9f, 3.5f, 2));
            Assert.AreEqual(1, CutawayView.FloorAt(3.4f, 3.5f, 2), "A character just above the upper floor's surface.");
            Assert.AreEqual(1, CutawayView.FloorAt(20f, 3.5f, 2), "Clamped to the top floor.");
            Assert.AreEqual(0, CutawayView.FloorAt(-1f, 3.5f, 2), "Clamped to the ground floor.");
        }

        [Test]
        public void CutawayView_FacesCamera_IsTheWallBetweenCameraAndHouse()
        {
            Assert.IsTrue(CutawayView.FacesCamera(Facing.South, 0f), "Looking north, the south wall faces the camera.");
            Assert.IsFalse(CutawayView.FacesCamera(Facing.North, 0f));
            Assert.IsTrue(CutawayView.FacesCamera(Facing.West, 45f), "Looking north-east, the west wall faces the camera.");
            Assert.IsTrue(CutawayView.FacesCamera(Facing.South, 45f));
            Assert.IsFalse(CutawayView.FacesCamera(Facing.East, 45f));
        }

        [Test]
        public void Settings_TooSteepStairs_Fail()
        {
            Assert.Throws<ArgumentException>(() => new StartHouseSettings().WithStairs(4, 4).Validated());
        }

        [Test]
        public void Settings_RoomsTooSmallForADoor_Fail()
        {
            Assert.Throws<ArgumentException>(() => new StartHouseSettings().WithRoomCells(4, 20).WithOpenings(3, 2, 2).Validated());
        }

        [Test]
        public void Settings_MaxRoomBelowTwiceTheMinimum_Fails()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithRoomCells(12, 22));
        }

        [Test]
        public void Look_OpeningsAboveTheCeiling_Fail()
        {
            Assert.Throws<ArgumentException>(() => new StartHouseLook().WithOpenings(0.9f, 2.3f).WithWindowTops(3.4f, 2.3f).ValidatedFor(new StartHouseSettings()));
            Assert.Throws<ArgumentException>(() => new StartHouseLook().WithOpenings(0.9f, 2.3f).WithWindowTops(2.8f, 3.4f).ValidatedFor(new StartHouseSettings()));
        }

        [Test]
        public void Look_WindowTopBelowItsSill_Fails()
        {
            Assert.Throws<ArgumentException>(() => new StartHouseLook().WithOpenings(0.9f, 2.3f).WithWindowTops(2.8f, 0.8f).ValidatedFor(new StartHouseSettings()));
        }

        [Test]
        public void Look_GroundWindowsAreTallerThanUpperOnes()
        {
            StartHouseLook look = new StartHouseLook();

            Assert.Greater(look.WindowTopMetres(0), look.WindowTopMetres(1));
            Assert.AreEqual(look.UpperWindowTopMetres, look.WindowTopMetres(2));
        }

        [Test]
        public void Placement_PicksTheFieldNearestThePlayerEntry_SkippingTakenPlots()
        {
            Plot far = Field(30, 0);
            Plot near = Field(0, 0);
            Plot taken = Field(0, 20);
            var layout = new CityLayout(new CityGrid(50, 50, 2f), Array.Empty<GridRect>(), new[] { far, near, taken });

            StartHouseSite site = new StartHousePlacement(6, 6, 2).Place(layout, new GridPosition(0, 25), new[] { taken });

            Assert.AreSame(near, site.Replaced);
            Assert.AreEqual(6, site.House.Width);
            Assert.IsTrue(near.Area.Contains(site.House.Min));
        }

        [Test]
        public void Placement_KeepsItsDistance_AndOnlyTakesAllowedPlots()
        {
            Plot near = Field(0, 0);
            Plot middle = Field(20, 0);
            Plot far = Field(40, 0);
            var layout = new CityLayout(new CityGrid(50, 50, 2f), Array.Empty<GridRect>(), new[] { far, near, middle });
            var start = new GridPosition(5, 5);

            Assert.AreSame(middle, new StartHousePlacement(6, 6, 2).AtLeastAway(10f).Place(layout, start, Array.Empty<Plot>()).Replaced);
            Assert.AreSame(far, new StartHousePlacement(6, 6, 2).AtLeastAway(10f).OnlyWhere(area => area.Min.X != 20).Place(layout, start, Array.Empty<Plot>()).Replaced);
            Assert.Throws<InvalidOperationException>(() => new StartHousePlacement(6, 6, 2).AtLeastAway(60f).Place(layout, start, Array.Empty<Plot>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHousePlacement(6, 6, 2).AtLeastAway(-1f));
        }

        [Test]
        public void Placement_NoFieldBigEnough_Fails()
        {
            var layout = new CityLayout(new CityGrid(50, 50, 2f), Array.Empty<GridRect>(), new[] { Field(0, 0) });

            Assert.Throws<InvalidOperationException>(() => new StartHousePlacement(12, 12, 0).Place(layout, new GridPosition(0, 0), Array.Empty<Plot>()));
        }

        [Test]
        public void ShippedFile_LoadsAndFitsTheShippedTown()
        {
            StartHouseConfig config = ConfigFile.Read<StartHouseConfig>(StartHouseConfig.FileName);
            StartHouseSettings settings = config.ToSettings();
            StartHouseLook look = config.ToLook(settings);
            CanalTown town = new CanalTownGenerator(WorldSeed, TownConfig.Load().CanalTown).Generate();
            CityLayout layout = new PlotUsePlanner(BuildingsConfig.Load()).Plan(town.Layout, WorldSeed);
            int Cells(float metres) => (int)Math.Ceiling(metres / layout.CellSize);
            var placement = new StartHousePlacement(Cells(settings.WidthMetres), Cells(settings.DepthMetres), Cells(look.GroundMarginMetres));

            StartHouseSite site = placement.Place(layout, town.PlayerEntry, new[] { ShowcaseHouse.Place(layout).Replaced });

            Assert.IsNotNull(site);
        }

        private static Plot Field(int x, int y)
        {
            return new Plot(new GridRect(new GridPosition(x, y), 10, 10), 1, PlotUse.Field);
        }
    }
}

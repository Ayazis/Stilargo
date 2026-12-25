using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Fog
{
    public sealed class InteriorFogTests
    {
        private static readonly WorldPoint Origin = new WorldPoint(10f, 20f);
        private static readonly WorldPoint Start = new WorldPoint(11.5f, 22.5f);
        private static readonly WorldPoint Across = new WorldPoint(16.5f, 22.5f);
        private static readonly WorldPoint Outside = new WorldPoint(8.5f, 22.5f);

        private static InteriorSight House()
        {
            var room = new RoomKind("Room", "Room");
            var left = new LayoutRoom(new GridRect(new GridPosition(0, 0), 4, 6), room);
            var right = new LayoutRoom(new GridRect(new GridPosition(4, 0), 4, 6), room);
            var area = new GridRect(new GridPosition(0, 0), 8, 6);
            var entrance = Wall(4, 2, 1, WallPieceKind.Door);
            var ground = new FloorLayout(0, area, new[] { left, right }).WithWalls(new[]
            {
                Wall(4, 0, 2, WallPieceKind.Solid), entrance, Wall(4, 3, 3, WallPieceKind.Solid),
                Wall(0, 0, 2, WallPieceKind.Solid), Wall(0, 2, 1, WallPieceKind.Window), Wall(0, 3, 3, WallPieceKind.Solid)
            }).WithFurniture(new[]
            {
                new FurniturePiece(new GridRect(new GridPosition(2, 4), 1, 1), FurnitureHeight.Tall),
                new FurniturePiece(new GridRect(new GridPosition(2, 1), 1, 1), FurnitureHeight.Low)
            });
            var upstairs = new FloorLayout(1, area, new[] { left, right });
            var layout = new InteriorLayout(new[] { ground, upstairs }, entrance, left);
            return new InteriorSight(layout, new StartHouseSettings().WithGrid(1f, 3.5f), Origin);
        }

        private static void RevealFromStart(InteriorFog fog)
        {
            fog.BeginRefresh();
            foreach (object _ in fog.Reveal(Start, 12f, _ => true))
            {
            }

            fog.EndRefresh();
        }

        private static WallPiece Wall(int x, int y, int length, WallPieceKind kind)
        {
            return new WallPiece(new WallLine(new GridPosition(x, y), length, WallAxis.AlongY), kind);
        }

        [Test]
        public void DoorAndWindowPassSightBothWaysButNotThroughWallOrCorner()
        {
            InteriorSight sight = House();
            Assert.IsTrue(sight.IsClear(Outside, Across));
            Assert.IsTrue(sight.IsClear(Across, Outside));
            Assert.IsFalse(sight.IsClear(Start, new WorldPoint(16.5f, 23.5f)));
            Assert.IsFalse(sight.IsClear(Outside, new WorldPoint(16.5f, 20.5f)));
            Assert.IsFalse(sight.IsClear(new WorldPoint(11f, 21f), new WorldPoint(17f, 23f)));
        }

        [Test]
        public void LowFurnitureAllowsSightAndTallFurnitureHidesOnlyWhatIsBehindIt()
        {
            InteriorSight sight = House();
            Assert.IsTrue(sight.IsClear(new WorldPoint(11.5f, 21.5f), new WorldPoint(13.5f, 21.5f)));
            Assert.IsTrue(sight.IsClear(new WorldPoint(11.5f, 24.5f), new WorldPoint(12.5f, 24.5f)));
            Assert.IsFalse(sight.IsClear(new WorldPoint(11.5f, 24.5f), new WorldPoint(13.5f, 24.5f)));
        }

        [Test]
        public void FirstRoomAndStreetThroughWindowThenOpeningsThenIndependentUpstairsExploration()
        {
            var grid = new VisibilityGrid(32, 32, 1f);
            grid.UseInterior(House());
            grid.Interior.StartInRoom(Start);
            var first = new StaticVisionSource(Start, 12f);
            grid.Register(first);
            grid.Refresh();
            Assert.IsTrue(grid.IsVisible(Start));
            Assert.IsFalse(grid.IsVisible(Across));
            Assert.IsTrue(grid.IsVisible(Outside), "The street shows through the start room's window from the start.");

            grid.Unregister(first);
            var moved = new StaticVisionSource(new WorldPoint(13.5f, 22.5f), 12f);
            grid.Register(moved);
            grid.Refresh();
            Assert.IsTrue(grid.IsVisible(Across));
            Assert.IsTrue(grid.IsVisible(Outside));
            var upstairs = new WorldPoint(13.5f, 4.5f, 22.5f);
            Assert.IsFalse(grid.IsVisible(upstairs));
            Assert.IsFalse(grid.HasLineOfSight(moved.Position, upstairs, 1.7f));

            grid.Unregister(moved);
            grid.Register(new StaticVisionSource(upstairs, 12f));
            grid.Refresh();
            Assert.IsTrue(grid.IsVisible(upstairs));
            Assert.AreEqual(VisibilityState.Explored, grid.Interior.StateAt(Across));
            Assert.IsFalse(grid.IsVisible(Across));
            grid.DisableFog();
            grid.Refresh();
            Assert.IsTrue(grid.IsVisible(Across));
        }

        [Test]
        public void OutsideObserverNeedsAnOpeningAndSeesOnlyGroundFloor()
        {
            var grid = new VisibilityGrid(32, 32, 1f);
            grid.UseInterior(House());
            grid.Register(new StaticVisionSource(Outside, 12f));
            grid.Refresh();
            Assert.IsTrue(grid.IsVisible(Across));
            Assert.IsFalse(grid.IsVisible(new WorldPoint(11.5f, 20.5f)));
            Assert.IsFalse(grid.IsVisible(new WorldPoint(11.5f, 4f, 22.5f)));
        }

        [Test]
        public void DoorwaySightResolvesTheShadowEdgeWithinOneLayoutCell()
        {
            var fog = new InteriorFog(House());
            var lit = new WorldPoint(15.5f, 23.15f);
            var shadowed = new WorldPoint(15.5f, 23.85f);
            Assert.AreEqual(fog.Sight.CellAt(lit), fog.Sight.CellAt(shadowed));

            RevealFromStart(fog);

            Assert.AreEqual(VisibilityState.Visible, fog.StateAt(lit));
            Assert.AreEqual(VisibilityState.Unseen, fog.StateAt(shadowed));
        }

        [Test]
        public void OpeningFogKeepsTheThresholdOfTheStartingRoom()
        {
            var fog = new InteriorFog(House());
            fog.StartInRoom(Start);

            RevealFromStart(fog);

            Assert.AreEqual(VisibilityState.Visible, fog.StateAt(new WorldPoint(13.9f, 22.5f)));
            Assert.AreEqual(VisibilityState.Unseen, fog.StateAt(new WorldPoint(14.1f, 22.5f)));
        }
    }
}

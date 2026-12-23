using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Sound;

namespace Stilargo.Tests.EditMode.Interiors
{
    /// <summary>Sight and sound in a house of two rooms with a wall between them, and the same upstairs.</summary>
    public sealed class HouseHolesTests
    {
        private const float StoreyMetres = 3.5f;
        private static readonly GridRect House = new GridRect(new GridPosition(0, 0), 12, 8);
        private static readonly WorldPoint West = new WorldPoint(3f, 0f, 4.5f);
        private static readonly WorldPoint East = new WorldPoint(9f, 0f, 4.5f);

        // A metre-wide hole in the middle of the wall between the rooms, at z 4 to 5.
        private static readonly WallHole Hole = new WallHole(4f, 5f, true);

        // Upstairs, at x 2 to 4 and z 3 to 5.
        private static readonly FloorArea FloorHole = new FloorArea((2f, 3f), (4f, 5f));

        private WallPiece _wall;
        private InteriorLayout _layout;

        [SetUp]
        public void Build()
        {
            var room = new RoomKind("Room", "Room");
            _wall = Between();
            FloorLayout[] floors = new[] { _wall, Between() }
                .Select((wall, index) => new FloorLayout(index, House, new[]
                {
                    new LayoutRoom(new GridRect(new GridPosition(0, 0), 6, 8), room), new LayoutRoom(new GridRect(new GridPosition(6, 0), 6, 8), room)
                }).WithWalls(new[] { wall })).ToArray();
            _layout = new InteriorLayout(floors, new WallPiece(new WallLine(new GridPosition(0, 0), 1, WallAxis.AlongX), WallPieceKind.Door), floors[0].Rooms[0]);
        }

        [Test]
        public void Sight_ThroughAHoleInTheWall_WorksBothWaysButNotBesideIt()
        {
            InteriorSight sight = SightWith(Hole);

            Assert.IsTrue(sight.IsClear(West, East));
            Assert.IsTrue(sight.IsClear(East, West));
            Assert.IsFalse(sight.IsClear(new WorldPoint(3f, 0f, 2f), new WorldPoint(9f, 0f, 2f)));
            Assert.IsFalse(SightWith().IsClear(West, East));
        }

        [Test]
        public void BreakAboveEyeHeight_LetsSoundThroughButNotSight()
        {
            InteriorSight sight = SightWith(new WallHole(4f, 5f, false));

            Assert.IsFalse(sight.IsClear(West, East));
            Assert.AreEqual(SoundBarrier.None, sight.SoundBarrierBetween(West, East));
        }

        [Test]
        public void Sound_ThroughAHoleInTheWall_IsNotMuffled()
        {
            Assert.AreEqual(SoundBarrier.Solid, SightWith().SoundBarrierBetween(West, East));
            Assert.AreEqual(SoundBarrier.None, SightWith(Hole).SoundBarrierBetween(West, East));
            Assert.IsTrue(SoundIn(SightWith(Hole)).Spread(ToVector(West), 10f).Reaches(ToVector(East)));
            Assert.IsFalse(SoundIn(SightWith()).Spread(ToVector(West), 10f).Reaches(ToVector(East)));
        }

        [Test]
        public void Sound_ThroughAHoleInTheFloor_ReachesTheOtherStorey()
        {
            var upstairs = new Vector3(3f, StoreyMetres, 4f);
            var downstairs = new Vector3(4f, 0f, 4f);

            Assert.IsTrue(SoundIn(SightWithFloorHole()).Spread(upstairs, 10f).Reaches(downstairs));
            Assert.IsTrue(SoundIn(SightWithFloorHole()).Spread(downstairs, 10f).Reaches(upstairs));
            Assert.IsFalse(SoundIn(SightWith()).Spread(upstairs, 10f).Reaches(downstairs));
        }

        [Test]
        public void Sight_ThroughAHoleInTheFloor_WorksBothWaysOnlyOnTheLineThroughIt()
        {
            InteriorSight sight = SightWithFloorHole();
            var beside = new WorldPoint(1.5f, StoreyMetres, 4f);
            var below = new WorldPoint(4.5f, 0f, 4f);

            Assert.IsTrue(sight.IsClear(beside, below));
            Assert.IsTrue(sight.IsClear(below, beside));
            Assert.IsFalse(sight.IsClear(beside, new WorldPoint(1.5f, 0f, 4f)), "Right under solid boards");
            Assert.IsFalse(sight.IsClear(beside, East), "Behind the wall downstairs");
            Assert.IsFalse(SightWith().IsClear(beside, below));
        }

        [Test]
        public void Fog_LiftsBelowAHoleInTheFloor()
        {
            var grid = new VisibilityGrid(32, 32, 1f);
            grid.UseInterior(SightWithFloorHole());
            grid.Register(new StaticVisionSource(new WorldPoint(1.5f, StoreyMetres, 4f), 12f));
            grid.Refresh();

            Assert.IsTrue(grid.IsVisible(new WorldPoint(4.5f, 0f, 4f)));
            Assert.IsFalse(grid.IsVisible(new WorldPoint(1.5f, 0f, 4f)));
            Assert.IsFalse(grid.IsVisible(new WorldPoint(9f, 0f, 4f)));
        }

        [Test]
        public void FloorWalk_HoleAcrossTheWholeRoom_CutsItOff()
        {
            FloorWalk walk = WalkRound();

            Assert.IsTrue(walk.StaysWholeWith(new[] { FloorHole }));
            Assert.IsFalse(walk.StaysWholeWith(new[] { new FloorArea((0f, 3f), (6f, 5f)) }));
        }

        [Test]
        public void FloorWalk_HoleBesideAProp_BlocksTheWayPastIt()
        {
            var bed = new FloorArea((4f, 3f), (6f, 5f));

            Assert.IsTrue(WalkRound(bed).StaysWholeWith(Array.Empty<FloorArea>()));
            Assert.IsFalse(WalkRound(bed).StaysWholeWith(new[] { new FloorArea((0.5f, 3f), (3.5f, 5f)) }));
        }

        [Test]
        public void FloorWalk_HoleWhereSomebodyMustStand_IsNotAllowed()
        {
            var walk = new FloorWalk(_layout.Floors[1], (Array.Empty<FloorArea>(), new[] { (3f, 4f) }), 1f);

            Assert.IsFalse(walk.StaysWholeWith(new[] { FloorHole }));
        }

        [Test]
        public void ShrunkBy_WideAndNarrowSides_KeepsTheMiddleAndTheLeastWidth()
        {
            FloorArea guard = new FloorArea((2f, 3f), (5f, 3.6f)).ShrunkBy(0.5f, 0.4f);

            Assert.AreEqual(2.5f, guard.West, 0.001f);
            Assert.AreEqual(4.5f, guard.East, 0.001f);
            Assert.AreEqual(3.1f, guard.South, 0.001f);
            Assert.AreEqual(3.5f, guard.North, 0.001f);
        }

        [Test]
        public void AddTo_GroundFloor_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HouseHoles().AddTo(0, FloorHole));
        }

        private FloorWalk WalkRound(params FloorArea[] obstacles)
        {
            return new FloorWalk(_layout.Floors[1], (obstacles, Array.Empty<(float, float)>()), 1f);
        }

        private InteriorSight SightWith(params WallHole[] holes)
        {
            var broken = new HouseHoles();
            broken.AddTo(_wall, holes);
            return Sight(broken);
        }

        private InteriorSight SightWithFloorHole()
        {
            var broken = new HouseHoles();
            broken.AddTo(1, FloorHole);
            return Sight(broken);
        }

        private InteriorSight Sight(HouseHoles holes)
        {
            return new InteriorSight(_layout, new StartHouseSettings().WithGrid(1f, StoreyMetres), new WorldPoint(0f, 0f, 0f)).WithHoles(holes);
        }

        private static SoundPropagation SoundIn(InteriorSight sight)
        {
            var grid = new VisibilityGrid(32, 32, 1f);
            grid.UseInterior(sight);
            return new SoundPropagation(new WorldSoundSpace(grid, 1.7f), new SoundTravelSettings());
        }

        private static WallPiece Between()
        {
            return new WallPiece(new WallLine(new GridPosition(6, 0), 8, WallAxis.AlongY), WallPieceKind.Solid);
        }

        private static Vector3 ToVector(WorldPoint point)
        {
            return new Vector3(point.X, point.Y, point.Z);
        }
    }
}

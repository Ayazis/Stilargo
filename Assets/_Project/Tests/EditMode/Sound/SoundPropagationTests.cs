using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Sound;
using Stilargo.Tests.EditMode.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Sound
{
    public sealed class SoundPropagationTests
    {
        private const float CornerKept = 0.5f;
        private const float DoorKept = 0.4f;
        private const float Close = 0.01f;

        // Two rooms of the test house: the inside door is at x 4, z 2-3.
        private static readonly Vector3 WestRoom = new Vector3(1.5f, 0f, 2.5f);
        private static readonly Vector3 EastBehindDoor = new Vector3(6.5f, 0f, 2.5f);
        private static readonly Vector3 EastRoundTheCorner = new Vector3(4.5f, 0f, 5.5f);

        private HouseDoors _doors;
        private SoundPropagation _sounds;

        [SetUp]
        public void BuildTheHouse()
        {
            InteriorLayout layout = DoorTestKit.Layout();
            _doors = DoorTestKit.Doors();
            _sounds = Sounds(layout, _doors);
        }

        [Test]
        public void InTheOpen_ASoundCarriesItsFullRadiusAllRound()
        {
            SoundPropagation sounds = SoundsIn(new VisibilityGrid(40, 40, 1f));
            var source = new Vector3(20.3f, 0f, 20.7f);

            SoundWave wave = sounds.Spread(source, 8f);

            for (int degrees = 0; degrees < 360; degrees += 15)
            {
                float angle = degrees * MathF.PI / 180f;
                var direction = new Vector3(MathF.Cos(angle), 0f, MathF.Sin(angle));
                Assert.AreEqual(1f, wave.RangeLeftAt(source + (direction * 7f)), Close, $"At {degrees} degrees");
                Assert.IsFalse(wave.Reaches(source + (direction * 8.2f)), $"At {degrees} degrees");
            }
        }

        [Test]
        public void ThroughAnOpenDoor_ASoundGoesStraightOnButBendsWeakerRoundTheCorner()
        {
            SoundWave wave = _sounds.Spread(WestRoom, 10f);

            Assert.AreEqual(5f, wave.RangeLeftAt(EastBehindDoor), Close);
            float bent = wave.RangeLeftAt(EastRoundTheCorner);
            float asFarInTheOpen = 10f - Vector3.Distance(WestRoom, EastRoundTheCorner);
            Assert.Greater(bent, 0f);
            Assert.Less(bent, asFarInTheOpen - 1f);
        }

        [Test]
        public void AShutDoorTakesMoreThanAnOpenOneAndLetsTheRestThrough()
        {
            DoorTestKit.Inside(_doors).TryClose();

            SoundWave wave = _sounds.Spread(WestRoom, 10f);

            // Three metres to the cell behind the door, and what the door leaves of the range runs on from there.
            Assert.AreEqual((7f * DoorKept) - 2f, wave.RangeLeftAt(EastBehindDoor), Close);
            Assert.IsFalse(_sounds.Spread(WestRoom, 6f).Reaches(EastBehindDoor));
        }

        [Test]
        public void ADoorIsHeardAtFullStrengthOnBothSidesWhenItShuts()
        {
            Door door = DoorTestKit.Inside(_doors);
            door.TrySlam();

            SoundWave wave = _sounds.Spread(door.Spot.Centre, 8f);

            Assert.AreEqual(5.5f, wave.RangeLeftAt(WestRoom), Close);
            Assert.AreEqual(5.5f, wave.RangeLeftAt(EastBehindDoor), Close);
        }

        [Test]
        public void WallsStopAllButTheLoudestSounds()
        {
            InteriorLayout closedOff = Layout(new[] { Wall(4, 0, 6, WallPieceKind.Solid), Wall(8, 0, 6, WallPieceKind.Solid), Side(0), Side(6) });
            SoundPropagation sounds = Sounds(closedOff, _doors);
            var justBehind = new Vector3(4.5f, 0f, 2.5f);

            Assert.IsFalse(sounds.Spread(WestRoom, 20f).Reaches(justBehind));
            Assert.IsTrue(sounds.Spread(WestRoom, 20f, 4f).Reaches(justBehind));
            Assert.IsFalse(sounds.Spread(WestRoom, 20f, 2f).Reaches(justBehind));
        }

        [Test]
        public void AWindowMufflesLikeAShutDoor()
        {
            InteriorLayout house = Layout(new[] { Wall(4, 0, 6, WallPieceKind.Window) });

            Assert.AreEqual((7f * DoorKept) - 2f, Sounds(house, _doors).Spread(WestRoom, 10f).RangeLeftAt(EastBehindDoor), Close);
        }

        [Test]
        public void SoundTakesTheStairsToTheNextStorey()
        {
            var stairs = new StairFlight(new GridRect(new GridPosition(5, 2), 2, 1), 1);
            InteriorLayout house = Layout(new[] { Wall(4, 0, 6, WallPieceKind.Solid) }, stairs);
            SoundPropagation sounds = Sounds(house, _doors);
            var upstairs = new Vector3(7.5f, 3.5f, 2.5f);

            SoundWave besideTheStairs = sounds.Spread(new Vector3(4.5f, 0f, 2.5f), 8f);
            Assert.Greater(besideTheStairs.RangeLeftAt(upstairs), 0f);
            Assert.Less(besideTheStairs.RangeLeftAt(upstairs), 8f - 3.5f);
            Assert.IsFalse(sounds.Spread(new Vector3(4.5f, 0f, 2.5f), 3f).Reaches(upstairs));
            Assert.IsFalse(sounds.Spread(new Vector3(0.5f, 0f, 2.5f), 5f).Reaches(new Vector3(0.5f, 3.5f, 2.5f)), "Not through the ceiling.");
        }

        [Test]
        public void BuildingsStopSoundWhichGoesRoundThem()
        {
            var grid = new VisibilityGrid(30, 30, 1f);
            grid.UseSightBlocker(new Block());
            var sounds = new SoundPropagation(new WorldSoundSpace(grid, 1.6f), new SoundTravelSettings().WithLosses(0.9f, DoorKept));
            var source = new Vector3(8.5f, 0f, 12.5f);
            var behind = new Vector3(15.5f, 0f, 12.5f);

            Assert.IsFalse(sounds.Spread(source, 9f).Reaches(behind));
            Assert.IsTrue(sounds.Spread(source, 23f).Reaches(behind));
            Assert.IsFalse(sounds.Spread(source, 23f).Reaches(new Vector3(12.5f, 0f, 12.5f)), "Not into the building.");
            Assert.IsTrue(sounds.Spread(new Vector3(12.5f, 0f, 12.5f), 9f).Reaches(source), "A shot from a window gets out.");
        }

        [Test]
        public void TheWaveKnowsHowFarItTravelledEverywhereItGot()
        {
            SoundWave wave = _sounds.Spread(WestRoom, 6f);

            Assert.Greater(wave.CellCount, 20);
            for (int cell = 0; cell < wave.CellCount; cell++)
            {
                Vector3 centre = wave.CentreOf(cell);
                SoundSample sample = wave.SampleIn(cell, centre);
                Assert.GreaterOrEqual(sample.TravelledMetres, Vector3.Distance(WestRoom, centre) - Close);
                Assert.LessOrEqual(sample.RangeLeftMetres, 6f - sample.TravelledMetres + Close);
            }
        }

        [Test]
        public void ASoundOfZeroMetresIsSilentAndEveryOtherOneIsAnnounced()
        {
            var field = new SoundField(_sounds);
            int made = 0;
            field.SoundMade += wave => made++;

            field.Make(WestRoom, 0f);
            Assert.AreEqual(0, made);
            field.Make(WestRoom, 3f);
            Assert.AreEqual(1, made);
        }

        [Test]
        public void SettingsRejectNonsense()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundTravelSettings().WithLosses(1.1f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundTravelSettings().WithLosses(0.5f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundTravelSettings().WithWave(0f, 0.5f, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _sounds.Spread(WestRoom, -1f));
        }

        [Test]
        public void ASoundRoundTheCornerSeemsToComeFromTheDoorway()
        {
            SoundWave wave = _sounds.Spread(WestRoom, 10f);

            Assert.AreEqual(WestRoom, wave.SeemsToComeFrom(EastBehindDoor, 1f), "In a straight line it comes from its source.");
            Vector3 doorway = wave.SeemsToComeFrom(EastRoundTheCorner, 1f);
            Assert.AreEqual(4f, doorway.X, 1.01f);
            Assert.AreEqual(2.5f, doorway.Z, 1.01f);
            Assert.AreEqual(WestRoom, wave.SeemsToComeFrom(EastRoundTheCorner, 20f), "Corners too close by are skipped.");
        }

        [Test]
        public void ASoundThatOnlyComesThroughWallsSeemsToComeFromItsSource()
        {
            InteriorLayout closedOff = Layout(new[] { Wall(4, 0, 6, WallPieceKind.Solid), Wall(8, 0, 6, WallPieceKind.Solid), Side(0), Side(6) });

            Assert.AreEqual(WestRoom, Sounds(closedOff, _doors).Spread(WestRoom, 20f, 8f).SeemsToComeFrom(EastBehindDoor, 1f));
        }

        [Test]
        public void ThePlayerHearsTheNextRoomThroughItsDoorway()
        {
            var ears = new PlayerEars(CreateSounds, () => EastRoundTheCorner, () => 0f, 20f);

            HeardSound sameRoom = ears.Hear(new Vector3(6.5f, 0f, 5.5f));
            HeardSound nextRoom = ears.Hear(WestRoom);

            Assert.AreEqual(1f, sameRoom.Openness, Close);
            Assert.AreEqual(new Vector3(6.5f, 0f, 5.5f), sameRoom.From);
            Assert.Greater(nextRoom.Openness, 0f);
            Assert.Less(nextRoom.Openness, 0.9f);
            Vector3 way = Vector3.Normalize(nextRoom.From - EastRoundTheCorner);
            Assert.Less(way.Z, -0.8f, "The doorway is south, though the sound was made to the west.");
            Assert.GreaterOrEqual(Vector3.Distance(nextRoom.From, EastRoundTheCorner), Vector3.Distance(WestRoom, EastRoundTheCorner) - Close);
        }

        [Test]
        public void ThePlayerHearsAShutDoorOnceTheOldWayIsForgotten()
        {
            float now = 0f;
            var ears = new PlayerEars(CreateSounds, () => EastBehindDoor, () => now, 20f);
            Assert.AreEqual(1f, ears.Hear(WestRoom).Openness, Close);

            DoorTestKit.Inside(_doors).TryClose();
            now = 10f;

            Assert.Less(ears.Hear(WestRoom).Openness, 0.6f);
        }

        [Test]
        public void TheLastWayAnswersWhileTheNextIsWorkedOut()
        {
            float now = 0f;
            var ears = new PlayerEars(CreateSounds, () => EastBehindDoor, () => now, 20f);
            ears.Hear(WestRoom);
            DoorTestKit.Inside(_doors).TryClose();
            now = 1f;

            Assert.IsFalse(ears.KeepUp(), "One step is not a whole wave.");
            Assert.AreEqual(1f, ears.Hear(WestRoom).Openness, Close);

            while (!ears.KeepUp())
            {
            }

            Assert.Less(ears.Hear(WestRoom).Openness, 0.6f);
            Assert.IsTrue(ears.KeepUp(), "Nothing to do until the ears move or time goes by.");
        }

        [Test]
        public void ASoundOutOfEarshotIsNotWorkedOut()
        {
            int looksAtTheClock = 0;
            var ears = new PlayerEars(CreateSounds, () => EastBehindDoor, () => looksAtTheClock++, 3f);

            HeardSound heard = ears.Hear(EastBehindDoor + (5f * Vector3.UnitX));

            Assert.AreEqual(0f, heard.Openness);
            Assert.AreEqual(0, looksAtTheClock, "Only a new wave asks for the time.");
        }

        [Test]
        public void ASoftSoundTooFarOffForItselfIsNotWorkedOut()
        {
            int looksAtTheClock = 0;
            var ears = new PlayerEars(CreateSounds, () => EastBehindDoor, () => looksAtTheClock++, 20f);
            Vector3 further = EastBehindDoor + (5f * Vector3.UnitX);

            Assert.AreEqual(0f, ears.Hear(further, 3f).Openness);
            Assert.AreEqual(0, looksAtTheClock, "Only a new wave asks for the time.");

            ears.Hear(further, 10f);
            Assert.Greater(looksAtTheClock, 0);
        }

        [Test]
        public void ASoundOutOfRangeOfTheEarsIsFullyBlocked()
        {
            var ears = new PlayerEars(CreateSounds, () => EastBehindDoor, () => 0f, 3f);

            Assert.AreEqual(0f, ears.Hear(WestRoom).Openness);
        }

        [Test]
        public void EchoesComeBackFromTheWallsAsFromAMirroredSource()
        {
            InteriorLayout house = Layout(new[] { Wall(4, 0, 6, WallPieceKind.Solid) });
            var space = SpaceOf(house, _doors);
            SoundWave wave = new SoundPropagation(space, new SoundTravelSettings()).Spread(WestRoom, 8f);

            var echoes = new SoundEchoes(space, 0.5f).Trace(wave);

            SoundEcho fromTheWall = echoes.First(echo => echo.Mirrored.Position.X > 4f);
            Assert.AreEqual(6.5f, fromTheWall.Mirrored.Position.X, Close);
            Assert.AreEqual(WestRoom.Z, fromTheWall.Mirrored.Position.Z, Close);
            Assert.IsTrue(echoes.Where(echo => echo.Mirrored.Position.X > 4f).All(echo => echo.Centre.X < 4f));
            Assert.IsEmpty(new SoundEchoes(space, 0f).Trace(wave));
        }

        [Test]
        public void InTheOpenThereAreNoEchoes()
        {
            var space = new WorldSoundSpace(new VisibilityGrid(40, 40, 1f), 1.6f);
            SoundWave wave = new SoundPropagation(space, new SoundTravelSettings()).Spread(new Vector3(20f, 0f, 20f), 8f);

            Assert.IsEmpty(new SoundEchoes(space, 0.5f).Trace(wave));
        }

        private static WorldSoundSpace SpaceOf(InteriorLayout layout, IDoorways doorways)
        {
            var grid = new VisibilityGrid(32, 32, 1f);
            grid.UseInterior(new InteriorSight(layout, new StartHouseSettings().WithGrid(1f, 3.5f), new WorldPoint(0f, 0f)).WithDoors(doorways));
            return new WorldSoundSpace(grid, 1.6f);
        }

        private SoundPropagation CreateSounds()
        {
            return Sounds(DoorTestKit.Layout(), _doors);
        }

        private static SoundPropagation Sounds(InteriorLayout layout, IDoorways doorways)
        {
            var grid = new VisibilityGrid(32, 32, 1f);
            grid.UseInterior(new InteriorSight(layout, new StartHouseSettings().WithGrid(1f, 3.5f), new WorldPoint(0f, 0f)).WithDoors(doorways));
            return SoundsIn(grid);
        }

        private static SoundPropagation SoundsIn(VisibilityGrid grid)
        {
            return new SoundPropagation(new WorldSoundSpace(grid, 1.6f), new SoundTravelSettings().WithLosses(CornerKept, DoorKept));
        }

        private static InteriorLayout Layout(WallPiece[] groundWalls, StairFlight stairs = null)
        {
            var area = new GridRect(new GridPosition(0, 0), 8, 6);
            var room = new LayoutRoom(area, new RoomKind("Room", "Room"));
            FloorLayout ground = new FloorLayout(0, area, new[] { room }).WithWalls(groundWalls).WithStairs(stairs, null);
            FloorLayout upper = new FloorLayout(1, area, new[] { room }).WithStairs(null, stairs);
            return new InteriorLayout(new[] { ground, upper }, groundWalls.First(), room);
        }

        private static WallPiece Wall(int x, int z, int length, WallPieceKind kind)
        {
            return new WallPiece(new WallLine(new GridPosition(x, z), length, WallAxis.AlongY), kind);
        }

        private static WallPiece Side(int z)
        {
            return new WallPiece(new WallLine(new GridPosition(0, z), 8, WallAxis.AlongX), WallPieceKind.Solid);
        }

        /// <summary>One tall building over cells 11 to 13 by 6 to 18.</summary>
        private sealed class Block : ISightBlocker
        {
            public float ObstacleHeightAt(int cellX, int cellY)
            {
                return cellX >= 11 && cellX <= 13 && cellY >= 6 && cellY <= 18 ? 10f : 0f;
            }
        }
    }
}

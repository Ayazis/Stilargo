using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Interiors.Dressing
{
    /// <summary>The shipped dressing in the shipped house, over several seeds.</summary>
    public sealed class RoomDressingPlannerTests
    {
        private const int SeedsToTry = 10;
        private const float ToleranceMetres = 0.001f;

        private StartHouseSettings _settings;
        private StartHouseLook _look;
        private InteriorSettings _interiors;
        private RoomDressingSettings _dressing;

        [OneTimeSetUp]
        public void LoadShippedConfig()
        {
            StartHouseConfig config = StartHouseConfig.Load();
            _settings = config.ToSettings();
            _look = config.ToLook(_settings);
            _interiors = InteriorsConfig.Load().ToSettings();
            _dressing = RoomDressingConfig.Load();
        }

        private InteriorLayout Layout(int seed)
        {
            return new InteriorLayoutPlanner(_settings, _interiors).Plan(seed);
        }

        private IReadOnlyList<DressingPiece> Dress(InteriorLayout layout, int seed)
        {
            return new RoomDressingPlanner(_dressing, _settings, _look).Plan(layout, seed);
        }

        private void ForEverySeed(Action<InteriorLayout, IReadOnlyList<DressingPiece>> check)
        {
            for (int seed = 0; seed < SeedsToTry; seed++)
            {
                InteriorLayout layout = Layout(seed);
                check(layout, Dress(layout, seed));
            }
        }

        [Test]
        public void Plan_SameSeed_DressesTheSame()
        {
            string[] first = Dress(Layout(3), 3).Select(Describe).ToArray();
            string[] second = Dress(Layout(3), 3).Select(Describe).ToArray();

            CollectionAssert.IsNotEmpty(first);
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Plan_LeavesLayoutFurnitureAndApproachesAlone()
        {
            for (int seed = 0; seed < SeedsToTry; seed++)
            {
                InteriorLayout layout = Layout(seed);
                string before = Describe(layout);

                Dress(layout, seed);

                Assert.AreEqual(before, Describe(layout), $"Seed {seed}");
            }
        }

        [Test]
        public void Plan_SolidProps_KeepOffFurnitureDoorsStairsAndSearchSpots()
        {
            ForEverySeed((layout, pieces) =>
            {
                foreach (DressingPiece piece in pieces.Where(piece => piece.Prop.IsSolid))
                {
                    FloorLayout floor = layout.Floors[piece.Floor];
                    Assert.IsFalse(floor.Furniture.Any(furniture => furniture.Area.Overlaps(piece.Area)), Describe(piece));
                    Assert.IsFalse(RoomKeepClear.Passages(floor, _settings.PassageCells).Any(piece.Area.Overlaps), Describe(piece));
                    Assert.IsFalse(RoomKeepClear.StandingSpots(layout, floor).Any(piece.Area.Overlaps), Describe(piece));
                }
            });
        }

        [Test]
        public void Plan_WithEveryPropInPlace_EveryFreeCellCanStillBeReached()
        {
            ForEverySeed((layout, pieces) =>
            {
                foreach (FloorLayout floor in layout.Floors)
                {
                    IEnumerable<FurniturePiece> solids = pieces.Where(piece => piece.Prop.IsSolid && piece.Floor == floor.Index)
                        .Select(piece => new FurniturePiece(piece.Area, FurnitureHeight.Low));
                    FloorLayout dressed = new FloorLayout(floor.Index, floor.Footprint, floor.Rooms)
                        .WithWalls(floor.Walls)
                        .WithStairs(floor.StairsUp, floor.StairsDown)
                        .WithFurniture(floor.Furniture.Concat(solids).ToList());
                    GridPosition arrival = floor.StairsDown?.Head ?? layout.Entrance.Line.Start;
                    Assert.IsTrue(FloorReach.IsAllReachable(dressed, arrival), $"Floor {floor.Index}");
                }
            });
        }

        [Test]
        public void Plan_EveryPieceStaysInsideOneRoom()
        {
            ForEverySeed((layout, pieces) =>
            {
                foreach (DressingPiece piece in pieces)
                {
                    LayoutRoom room = layout.Floors[piece.Floor].RoomAt(piece.Area.Min);
                    Assert.IsTrue(piece.Area.Cells().All(room.Area.Contains), Describe(piece));
                    Assert.IsTrue(room.Area.Contains(CellOf(piece.EastMetres, piece.NorthMetres)), Describe(piece));
                }
            });
        }

        [Test]
        public void Plan_FloorPropsStandClearOfTheWalls()
        {
            int found = 0;
            ForEverySeed((layout, pieces) =>
            {
                foreach (DressingPiece piece in pieces.Where(piece => piece.Prop.Place == PropPlace.Floor))
                {
                    found++;
                    GridRect room = layout.Floors[piece.Floor].RoomAt(piece.Area.Min).Area;
                    bool isClear = piece.Area.Min.X > room.Min.X && piece.Area.Min.Y > room.Min.Y && piece.Area.XMax < room.XMax && piece.Area.YMax < room.YMax;
                    Assert.IsTrue(isClear, Describe(piece));
                }
            });

            Assert.Greater(found, 0, "The shipped rooms have something on the floor.");
        }

        [Test]
        public void Plan_RadiatorsStandCentredUnderAWindow()
        {
            ForEverySeed((layout, pieces) =>
            {
                foreach (DressingPiece radiator in pieces.Where(piece => piece.Prop.Place == PropPlace.UnderWindow))
                {
                    Assert.IsTrue(layout.Floors[radiator.Floor].Walls.Any(wall => wall.Kind == WallPieceKind.Window && IsCentredOn(wall.Line, radiator)), Describe(radiator));
                }
            });
        }

        [Test]
        public void Plan_MostLivingRoomsAndKitchensGetTheirMainPiece()
        {
            int rooms = 0;
            int dressed = 0;
            ForEverySeed((layout, pieces) =>
            {
                foreach (LayoutRoom room in layout.Ground.Rooms.Where(room => room.Kind.Id == "LivingRoom" || room.Kind.Id == "Kitchen"))
                {
                    rooms++;
                    dressed += pieces.Any(piece => piece.Floor == 0 && piece.Prop.IsSolid && room.Area.Contains(piece.Area.Min)) ? 1 : 0;
                }
            });

            Assert.Greater(dressed, rooms * 0.8f, $"{dressed} of {rooms} rooms have a large prop.");
        }

        private GridPosition CellOf(float eastMetres, float northMetres)
        {
            return new GridPosition((int)Math.Floor(eastMetres / _settings.CellMetres), (int)Math.Floor(northMetres / _settings.CellMetres));
        }

        private bool IsCentredOn(WallLine window, DressingPiece piece)
        {
            bool isAlongX = window.Axis == WallAxis.AlongX;
            float middle = ((isAlongX ? window.Start.X : window.Start.Y) + (window.Length * 0.5f)) * _settings.CellMetres;
            float across = (isAlongX ? window.Start.Y : window.Start.X) * _settings.CellMetres;
            float along = isAlongX ? piece.EastMetres : piece.NorthMetres;
            float distance = Math.Abs((isAlongX ? piece.NorthMetres : piece.EastMetres) - across);
            return Math.Abs(along - middle) < ToleranceMetres && distance < piece.Prop.DepthMetres + _look.WallThicknessMetres;
        }

        private static string Describe(DressingPiece piece)
        {
            return $"{piece.Prop.Id} on floor {piece.Floor} at {piece.Area}, {piece.EastMetres:0.00} east {piece.NorthMetres:0.00} north, facing {piece.Front}";
        }

        private static string Describe(InteriorLayout layout)
        {
            return string.Join("\n", layout.Floors.SelectMany(floor => floor.Furniture.Select(piece =>
                $"{floor.Index} {piece.Area} {piece.Height} from {FurnitureAccess.Approach(floor, floor.RoomAt(piece.Area.Min), piece.Area)}")));
        }
    }
}

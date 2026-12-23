using System.Linq;
using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    /// <summary>
    /// A one-storey house of two 4×6 rooms, cells 1 m, origin at (0, 0): a front door in the south wall at x 1–2 and an
    /// inside door in the dividing wall at x 4, z 2–3.
    /// </summary>
    public static class DoorTestKit
    {
        public static readonly WallPiece FrontDoorway =
            new WallPiece(new WallLine(new GridPosition(1, 0), 1, WallAxis.AlongX), WallPieceKind.Door).Exterior(Facing.South);

        public static readonly WallPiece InsideDoorway =
            new WallPiece(new WallLine(new GridPosition(4, 2), 1, WallAxis.AlongY), WallPieceKind.Door);

        /// <summary>Inside the house, just north of the front door.</summary>
        public static readonly Vector3 Hall = new Vector3(1.5f, 0f, 1f);

        /// <summary>On the street, just south of the front door.</summary>
        public static readonly Vector3 Street = new Vector3(1.5f, 0f, -1f);

        public static InteriorLayout Layout()
        {
            var kind = new RoomKind("Room", "Room");
            var west = new LayoutRoom(new GridRect(new GridPosition(0, 0), 4, 6), kind);
            var east = new LayoutRoom(new GridRect(new GridPosition(4, 0), 4, 6), kind);
            var area = new GridRect(new GridPosition(0, 0), 8, 6);
            var ground = new FloorLayout(0, area, new[] { west, east }).WithWalls(new[]
            {
                new WallPiece(new WallLine(new GridPosition(4, 0), 2, WallAxis.AlongY), WallPieceKind.Solid),
                InsideDoorway,
                new WallPiece(new WallLine(new GridPosition(4, 3), 3, WallAxis.AlongY), WallPieceKind.Solid),
                FrontDoorway
            });
            return new InteriorLayout(new[] { ground }, FrontDoorway, west);
        }

        public static HouseDoors Doors(DoorSettings settings)
        {
            return new HouseDoors(Layout(), settings.WithEntranceCloseDelay(0f), Spot);
        }

        /// <summary>One 8×6 floor with the front door and <paramref name="count"/> inside doors side by side along z 3.</summary>
        public static HouseDoors DoorsWithInsideDoors(int count, DoorSettings settings)
        {
            var area = new GridRect(new GridPosition(0, 0), 8, 6);
            var room = new LayoutRoom(area, new RoomKind("Room", "Room"));
            var doorways = Enumerable.Range(0, count)
                .Select(x => new WallPiece(new WallLine(new GridPosition(x, 3), 1, WallAxis.AlongX), WallPieceKind.Door))
                .Append(FrontDoorway)
                .ToArray();
            FloorLayout ground = new FloorLayout(0, area, new[] { room }).WithWalls(doorways);
            return new HouseDoors(new InteriorLayout(new[] { ground }, FrontDoorway, room), settings, Spot);
        }

        public static HouseDoors DoorsWithEntranceOpenFor(float seconds)
        {
            return new HouseDoors(Layout(), new DoorSettings().WithEntranceCloseDelay(seconds), Spot);
        }

        public static HouseDoors Doors()
        {
            return Doors(new DoorSettings());
        }

        public static Door Front(HouseDoors doors)
        {
            return doors.All[1];
        }

        public static Door Inside(HouseDoors doors)
        {
            return doors.All[0];
        }

        // As the start house frame places it: the doorway's middle, across pointing out of the house or north/east.
        private static DoorSpot Spot(WallPiece doorway, int floor)
        {
            WallLine line = doorway.Line;
            bool isAlongX = line.Axis == WallAxis.AlongX;
            var start = new Vector3(line.Start.X, 0f, line.Start.Y);
            Vector3 centre = start + ((isAlongX ? Vector3.UnitX : Vector3.UnitZ) * (line.Length * 0.5f));
            Vector3 across = doorway.IsExterior ? -Vector3.UnitZ : Vector3.UnitX;
            return new DoorSpot(centre, across);
        }
    }
}

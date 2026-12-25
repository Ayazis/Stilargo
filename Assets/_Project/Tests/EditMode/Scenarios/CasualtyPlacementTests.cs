using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Scenarios;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class CasualtyPlacementTests
    {
        private const float CellMetres = 0.5f;
        private static readonly GridRect Room = new GridRect(new GridPosition(0, 0), 10, 14);
        private static readonly GridRect Cupboard = new GridRect(new GridPosition(9, 8), 1, 4);

        [Test]
        public void TheWholeBodyLiesClearOfWallsAndFurniture()
        {
            List<GridPosition> body = BodyIn(Floor(Cupboard));

            Assert.AreEqual(4, body.Count);
            foreach (GridPosition cell in body)
            {
                var around = new GridRect(new GridPosition(cell.X - 1, cell.Y - 1), 3, 3);
                Assert.IsTrue(around.Cells().All(Room.Contains), $"{cell} is against a wall.");
                Assert.IsFalse(around.Overlaps(Cupboard), $"{cell} is against the cupboard.");
            }
        }

        [Test]
        public void TheBodyLeavesPassagesFree()
        {
            var passage = new GridRect(new GridPosition(0, 0), 10, 7);

            Assert.IsFalse(BodyIn(Floor(Cupboard), passage).Any(passage.Contains));
        }

        [Test]
        public void ARoomWithoutOpenFloor_Throws()
        {
            var pile = new GridRect(new GridPosition(1, 1), 8, 12);

            Assert.Throws<InvalidOperationException>(() => BodyIn(Floor(pile)));
        }

        [Test]
        public void InTheShippedHouse_TheCompanionLiesClearOfSolidProps()
        {
            const int worldSeed = 0;
            StartHouseConfig config = StartHouseConfig.Load();
            StartHouseSettings house = config.ToSettings();
            InteriorLayout layout = new InteriorLayoutPlanner(house, InteriorsConfig.Load().ToSettings()).Plan(worldSeed);
            IReadOnlyList<DressingPiece> props = new RoomDressingPlanner(RoomDressingConfig.Load(), house, config.ToLook(house)).Plan(layout, worldSeed);
            FloorLayout upstairs = layout.Floors[1];
            LayoutRoom room = upstairs.Rooms[PharmacyConfig.Load().CompanionRoomNumber - 1];

            List<GridPosition> body = Between(CasualtyPlacement.In(upstairs, room, props, house).Find());

            Assert.IsFalse(props.Any(piece => piece.Floor == 1 && piece.Prop.IsSolid && body.Any(piece.Area.Contains)));
        }

        private static FloorLayout Floor(GridRect furniture)
        {
            return new FloorLayout(0, Room, new[] { new LayoutRoom(Room, new RoomKind("Room", "Room")) })
                .WithFurniture(new[] { new FurniturePiece(furniture, FurnitureHeight.Tall) });
        }

        private static List<GridPosition> BodyIn(FloorLayout floor, params GridRect[] passages)
        {
            return Between(new CasualtyPlacement(floor.FreeCells(floor.Rooms[0]), passages, CellMetres).Find());
        }

        private static List<GridPosition> Between((GridPosition Feet, GridPosition Head) body)
        {
            (GridPosition feet, GridPosition head) = body;
            var min = new GridPosition(Math.Min(feet.X, head.X), Math.Min(feet.Y, head.Y));
            return new GridRect(min, Math.Abs(feet.X - head.X) + 1, Math.Abs(feet.Y - head.Y) + 1).Cells().ToList();
        }
    }
}

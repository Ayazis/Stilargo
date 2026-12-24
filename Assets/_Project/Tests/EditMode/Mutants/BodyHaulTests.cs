using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Economy;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Mutants;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Interiors;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class BodyHaulTests
    {
        private const float ReachMetres = 2.5f;
        private static readonly Vector3 FarAway = 50f * Vector3.UnitX;

        private MutantBodies _bodies;
        private BodyHaul _haul;
        private HouseSearch _house;
        private FakeSelectable _soldier;
        private SearchContainer _cupboard;

        [SetUp]
        public void SetUp()
        {
            _soldier = new FakeSelectable(Vector3.Zero);
            _house = HouseWithOneCupboard();
            _cupboard = _house.CurrentRoom(_soldier).Containers.Single(item => item.IsCupboard);
            _bodies = new MutantBodies(new BodySettings(), new FakeSightLine());
            _haul = new BodyHaul(_bodies, new BodyCupboards(), () => _house.CurrentRoom(_soldier).Containers);
        }

        [Test]
        public void ACarriedBody_FollowsAndIsLaidDownWhereTheSoldierStands()
        {
            FakeFallenMutant fallen = PickUpNewBody();
            _haul.Follow(Vector3.UnitY);
            Assert.AreEqual(Vector3.UnitY, fallen.Position);
            Assert.IsFalse(_haul.CanPickUp(Vector3.Zero, ReachMetres));

            _haul.PutDown(FarAway);

            Assert.IsFalse(_haul.IsCarrying);
            Assert.AreEqual(FarAway, fallen.Position);
            Assert.IsTrue(_haul.CanPickUp(FarAway, ReachMetres));
        }

        [Test]
        public void AShutCupboard_HidesNothing()
        {
            FakeFallenMutant fallen = PickUpNewBody();

            _haul.PutDown(_cupboard.Centre);

            Assert.IsFalse(fallen.HasVanished);
        }

        [Test]
        public void AnOpenedCupboardInReach_HidesOneBody()
        {
            OpenCupboard();
            FakeFallenMutant first = PickUpNewBody();
            Assert.IsFalse(_haul.CanHide(FarAway));
            Assert.IsTrue(_haul.CanHide(_cupboard.Centre));

            _haul.PutDown(_cupboard.Centre);
            Assert.IsTrue(first.HasVanished);
            Assert.IsFalse(_haul.IsCarrying);

            FakeFallenMutant second = PickUpNewBody();
            _haul.PutDown(_cupboard.Centre);
            Assert.IsFalse(second.HasVanished, "The cupboard is full.");
        }

        [Test]
        public void ADroppedBody_IsNotHidden()
        {
            OpenCupboard();
            FakeFallenMutant fallen = PickUpNewBody();

            _haul.Drop(_cupboard.Centre);

            Assert.IsFalse(fallen.HasVanished);
            Assert.IsFalse(_haul.IsCarrying);
        }

        private FakeFallenMutant PickUpNewBody()
        {
            var fallen = new FakeFallenMutant { Position = -FarAway };
            _bodies.Add(fallen);
            _haul.PickUp(-FarAway, ReachMetres);
            Assert.IsTrue(_haul.IsCarrying);
            return fallen;
        }

        private void OpenCupboard()
        {
            _soldier.Position = _cupboard.Centre;
            _house.Interact(_soldier, _cupboard);
            Assert.IsTrue(_cupboard.IsOpen);
        }

        private HouseSearch HouseWithOneCupboard()
        {
            var area = new GridRect(new GridPosition(0, 0), 16, 16);
            var hall = new LayoutRoom(area, new RoomKind("Hall", "Hall"));
            var ground = new FloorLayout(0, area, new[] { hall }).WithFurniture(new[]
            {
                new FurniturePiece(new GridRect(area.Min, 2, 2), FurnitureHeight.Low),
                new FurniturePiece(new GridRect(new GridPosition(14, 14), 2, 2), FurnitureHeight.Tall),
            });
            var door = new WallPiece(new WallLine(area.Min, 2, WallAxis.AlongX), WallPieceKind.Door);
            var interior = new WalkableInterior(new InteriorLayout(new[] { ground }, door, hall), InteriorTestKit.Settings().FloorNames);
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            return new HouseSearch(new CaptureSettings(), new FakeRandomSource(0.5f))
                .Stock(interior, new StartHouseSettings(), (cell, level) => new Vector3(cell.X, level, cell.Y))
                .Watch(new Dictionary<ISelectable, UnitCombat> { { _soldier, combat } }, _ => interior.StartingRoom, new Wallet());
        }
    }
}

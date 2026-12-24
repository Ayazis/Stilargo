using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Fog;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Interiors.BreakIns;
using Stilargo.Tests.EditMode.Interiors.Doors;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class WindowInteractionTests
    {
        private HouseWindow _window;
        private FakeSelectable _unit;
        private SurvivorGear _gear;
        private DoorActions _actions;
        private WindowInteraction _interaction;
        private PeekMenu _peeks;
        private bool _isFit;

        [SetUp]
        public void SetUp()
        {
            DoorSettings settings = WindowTestKit.Doors();
            _window = WindowTestKit.Window();
            _unit = new FakeSelectable(new Vector3(5.5f, 0f, 1f));
            _gear = new SurvivorGear(new GearSettings());
            var combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
            combat.Carry(_gear);
            var selection = new UnitSelection();
            selection.Add(new[] { _unit });
            _actions = new DoorActions(DoorTestKit.Doors(settings), new Dictionary<ISelectable, UnitCombat> { { _unit, combat } });
            _isFit = true;
            var passage = new FakeWindowPassage(_window);
            WindowClimbing climbing = new WindowClimbing(_actions, new WindowSettings(), window => passage).WithFitnessCheck(unit => _isFit);
            var peek = new WindowPeek(_window);
            var places = new PeekPlaces();
            places.Add(peek);
            _peeks = new PeekMenu(selection, new Peeking(_actions, settings, new VisibilityGrid(16, 16, 1f)), places);
            var menu = new WindowMenu(selection, new BarricadeMenu(selection, settings, _actions), climbing, _peeks);
            _interaction = new WindowInteraction(menu, peek, _window, window => true);
        }

        [Test]
        public void WithoutPlanksItSaysWhatIsNeededAndStaysAMoveOrder()
        {
            StringAssert.Contains("Needs 2 planks · carrying 0", _interaction.DetailText);
            Assert.IsFalse(_interaction.TryRightClick());
        }

        [Test]
        public void ARightClickBoardsItUpInTime_AndAnotherTearsItDown()
        {
            PackPlanks();
            Assert.IsTrue(_interaction.TryRightClick());
            _actions.Tick(4f);
            StringAssert.StartsWith("Barricading", _interaction.DetailText);
            Assert.IsTrue(_interaction.TryRightClick(), "A second click doesn't cancel the work.");
            _actions.Tick(4f);
            Assert.IsTrue(_window.IsBarricaded);
            Assert.AreEqual(0, _gear.Planks);

            StringAssert.StartsWith("Tear down", _interaction.DetailText);
            Assert.IsTrue(_interaction.TryRightClick());
            _actions.Tick(4f);
            Assert.IsFalse(_window.IsBarricaded);
            Assert.AreEqual(2, _gear.Planks);
        }

        [Test]
        public void OutOfReachTheSoldierWalksToItOnTheInsideFirst()
        {
            PackPlanks();
            _unit.Position = new Vector3(5.5f, 0f, 5f);
            Assert.IsTrue(_interaction.TryRightClick());
            Assert.IsNull(_actions.WorkOf(_unit));
            Assert.Greater(_unit.FakeOrders.MoveTargets.Single().Z, 0f);

            _unit.Position = new Vector3(5.5f, 0f, -1f);
            Assert.IsFalse(_actions.InReach(_unit, _window), "The planks go up from inside.");
        }

        [Test]
        public void ALeftClickClimbsOutAndSaysHowLoudThatIs()
        {
            StringAssert.Contains("Climb out", _interaction.ClickText);
            Assert.AreEqual(WindowSettings.DefaultClimbNoiseMetres, _interaction.NoiseMetres);
            _interaction.Click();
            Assert.Less(_unit.FakeOrders.MoveTargets.Single().Z, 0f);
        }

        [Test]
        public void FromTheStreetItCanBeClimbedButNotBoardedUp()
        {
            PackPlanks();
            _unit.Position = new Vector3(5.5f, 0f, -1f);
            StringAssert.Contains("Climb in", _interaction.ClickText);
            Assert.IsFalse(_interaction.CanRightClick);
            Assert.IsFalse(_interaction.TryRightClick());
            Assert.IsEmpty(_interaction.DetailText);

            _window.Barricade();
            Assert.IsFalse(_interaction.CanClick);
            StringAssert.Contains("from inside", _interaction.DetailText);
        }

        [Test]
        public void AHurtSoldierIsToldWhyTheyCantClimb()
        {
            _isFit = false;
            Assert.IsFalse(_interaction.CanClick);
            StringAssert.Contains("too hurt", _interaction.ClickText);
        }

        [Test]
        public void ThePeekKeyPeeksPastTheWindow()
        {
            StringAssert.Contains("V · Peek past the window", _interaction.ClickText);
            _unit.Position = new Vector3(5.5f, 0f, 0.7f);
            _peeks.Toggle(_interaction.PeekPlace);
            Assert.IsTrue(_peeks.IsPeeking);
            Assert.Less(_peeks.View.Position.Z, 0f, "The view starts outside.");
        }

        private void PackPlanks()
        {
            _gear.TryPack(PackItem.Plank);
            _gear.TryPack(PackItem.Plank);
        }
    }
}

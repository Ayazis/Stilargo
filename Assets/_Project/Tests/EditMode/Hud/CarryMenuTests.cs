using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Hud;
using Stilargo.Core.Injuries;
using Stilargo.Core.Selection;
using Stilargo.Tests.EditMode.Selection;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class CarryMenuTests
    {
        private UnitSelection _selection;
        private FakeSelectable _unit;
        private FakeCarrier _carrier;
        private CarryMenu _menu;

        [SetUp]
        public void SetUp()
        {
            _selection = new UnitSelection();
            _unit = new FakeSelectable();
            _carrier = new FakeCarrier();
            _menu = new CarryMenu(_selection, new Dictionary<ISelectable, ICasualtyCarrier> { { _unit, _carrier } });
        }

        [Test]
        public void NothingSelected_IsHidden()
        {
            _carrier.CanPickUp = true;

            Assert.IsFalse(_menu.IsShown);
        }

        [Test]
        public void SelectedNextToWounded_ShowsCarry()
        {
            _carrier.CanPickUp = true;
            _selection.Replace(new[] { _unit });

            Assert.IsTrue(_menu.IsShown);
            Assert.AreEqual("Carry wounded", _menu.ButtonText);
        }

        [Test]
        public void SelectedWithNobodyNear_IsHidden()
        {
            _selection.Replace(new[] { _unit });

            Assert.IsFalse(_menu.IsShown);
        }

        [Test]
        public void Toggle_PicksUpThenPutsDown()
        {
            _carrier.CanPickUp = true;
            _selection.Replace(new[] { _unit });

            _menu.Toggle();
            Assert.IsTrue(_carrier.IsCarrying);
            Assert.AreEqual("Put down", _menu.ButtonText);

            _menu.Toggle();
            Assert.IsFalse(_carrier.IsCarrying);
        }

        [Test]
        public void ABody_IsCarriedAndHiddenByItsOwnWords()
        {
            _carrier.CanPickUp = true;
            _carrier.HandlesBody = true;
            _selection.Replace(new[] { _unit });
            Assert.AreEqual("Carry body", _menu.ButtonText);

            _menu.Toggle();
            Assert.AreEqual("Put down", _menu.ButtonText);

            _carrier.CanHideBody = true;
            Assert.AreEqual("Hide in cupboard", _menu.ButtonText);
        }

        private sealed class FakeCarrier : ICasualtyCarrier
        {
            public bool IsCarrying { get; private set; }

            public bool CanPickUp { get; set; }

            public bool HandlesBody { get; set; }

            public bool CanHideBody { get; set; }

            public void PickUp()
            {
                IsCarrying = true;
            }

            public void PutDown()
            {
                IsCarrying = false;
            }
        }
    }
}

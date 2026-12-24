using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Tests.EditMode.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors.BreakIns
{
    public sealed class HouseWindowTests
    {
        private HouseWindow _window;
        private List<DoorHappening> _happenings;

        [SetUp]
        public void SetUp()
        {
            _window = WindowTestKit.Window();
            _happenings = new List<DoorHappening>();
            _window.Happened += (window, happening) => _happenings.Add(happening);
        }

        [Test]
        public void ItKeepsMutantsOutUntilItIsBashedIn()
        {
            _window.Bash(19f);
            Assert.IsTrue(_window.KeepsMutantsOut);
            _window.Bash(1f);
            Assert.IsFalse(_window.KeepsMutantsOut);
            CollectionAssert.AreEqual(new[] { DoorHappening.Broke }, _happenings);
        }

        [Test]
        public void PlanksTakeTheBlowsFirst()
        {
            _window.Barricade();
            _window.Bash(59f);
            Assert.AreEqual(1f, _window.HealthFraction);
            _window.Bash(11f);
            Assert.IsFalse(_window.IsBarricaded);
            Assert.AreEqual(0.5f, _window.HealthFraction);
            CollectionAssert.AreEqual(new[] { DoorHappening.Barricaded, DoorHappening.BarricadeBattered }, _happenings);
        }

        [Test]
        public void ABrokenWindowCanStillBeBoardedUp()
        {
            _window.Bash(20f);
            _window.Barricade();
            Assert.IsTrue(_window.KeepsMutantsOut);
            _window.Bash(60f);
            Assert.IsFalse(_window.KeepsMutantsOut);
        }

        [Test]
        public void NobodyBoardsItUpWhileSomethingClimbsThrough()
        {
            _window.Bash(20f);
            _window.IsClimbed = true;
            Assert.IsFalse(_window.CanBarricade);
            Assert.Throws<InvalidOperationException>(() => _window.Barricade());
        }

        [Test]
        public void OnlyWholePlanksComeBack()
        {
            _window.Barricade();
            Assert.AreEqual(2, _window.TearDownBarricade());
            _window.Barricade();
            _window.Bash(1f);
            Assert.AreEqual(1, _window.TearDownBarricade());
            Assert.Throws<InvalidOperationException>(() => _window.TearDownBarricade());
        }

        [Test]
        public void ItIsWorkedOnFromInsideOnly()
        {
            Assert.IsTrue(_window.CanWorkFrom(new Vector3(5.5f, 0f, 1f)));
            Assert.IsFalse(_window.CanWorkFrom(new Vector3(5.5f, 0f, -1f)));
            Assert.Greater(_window.StandPoint(new Vector3(5.5f, 0f, -1f), 0.9f).Z, 0f);
        }

        [Test]
        public void ADoorIsNoWindow()
        {
            Assert.Throws<ArgumentException>(() => new HouseWindow(DoorTestKit.FrontDoorway, default, new WindowSettings(), new DoorSettings()));
        }
    }
}

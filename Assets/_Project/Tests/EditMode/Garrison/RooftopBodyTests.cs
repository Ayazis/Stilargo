using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using Stilargo.Gameplay.Garrison;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Garrison
{
    public sealed class RooftopBodyTests
    {
        private const float SlotHeight = 12f;
        private const float FloorHeight = 6f;
        private const float Tolerance = 0.001f;
        private static readonly Vector3 Slot = new Vector3(0f, SlotHeight, 0f);

        private GameObject _unit;
        private Transform _body;

        [SetUp]
        public void SetUp()
        {
            _unit = new GameObject("Unit");
            _unit.transform.position = Slot;
            _body = new GameObject("Body").transform;
            _body.SetParent(_unit.transform, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_unit);
            if (_body != null)
            {
                Object.DestroyImmediate(_body.gameObject);
            }
        }

        private static RoofHeights FloorAt(float centreX)
        {
            var roofs = new RoofHeights();
            roofs.Add(new Floor(centreX));
            return roofs;
        }

        [Test]
        public void StandOn_PutsTheBodyOnTheRuin_AndLeavesTheUnitInItsSlot()
        {
            new RooftopBody(_body, FloorAt(0f)).StandOn(Slot);

            Assert.AreEqual(FloorHeight, _body.position.y, Tolerance);
            Assert.AreEqual(SlotHeight, _unit.transform.position.y, Tolerance);
        }

        [Test]
        public void StandOn_AWholeHouse_ChangesNothing()
        {
            new RooftopBody(_body, FloorAt(100f)).StandOn(Slot);

            Assert.AreEqual(SlotHeight, _body.position.y, Tolerance);
        }

        [Test]
        public void StepOff_AfterMovingBetweenSlots_BringsTheBodyBack()
        {
            var body = new RooftopBody(_body, FloorAt(0f));
            body.StandOn(Slot);
            body.StandOn(Slot);

            body.StepOff();

            Assert.AreEqual(0f, _body.localPosition.y, Tolerance);
        }

        [Test]
        public void StepOff_LeavesAFallenBodyWhereItLies()
        {
            var body = new RooftopBody(_body, FloorAt(0f));
            body.StandOn(Slot);
            _body.SetParent(null, true);

            body.StepOff();

            Assert.AreEqual(FloorHeight, _body.position.y, Tolerance);
        }

        private sealed class Floor : IRoofSurface
        {
            private const float HalfSizeMetres = 4f;

            private readonly float _centreX;

            public Floor(float centreX)
            {
                _centreX = centreX;
            }

            public bool TryGetHeight(WorldPoint point, out float height)
            {
                height = FloorHeight;
                return Mathf.Abs(point.X - _centreX) <= HalfSizeMetres && Mathf.Abs(point.Z) <= HalfSizeMetres;
            }
        }
    }
}

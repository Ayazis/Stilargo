using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Orders;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class DoorsOnTheWayTests
    {
        private static readonly Vector3 FarWest = new Vector3(2f, 0f, 5f);
        private static readonly Vector3 FarEast = new Vector3(6f, 0f, 5f);

        private HouseDoors _doors;
        private Door _front;
        private Door _inside;
        private DoorsOnTheWay _way;
        private List<float> _noises;

        [SetUp]
        public void SetUp()
        {
            _doors = DoorTestKit.Doors(new DoorSettings().WithUse(1.5f, 3f, 0.5f));
            _front = DoorTestKit.Front(_doors);
            _inside = DoorTestKit.Inside(_doors);
            _way = new DoorsOnTheWay(_doors, point => 0, WalkMetres);
            _noises = new List<float>();
            _way.NoiseMade += (point, radius) => _noises.Add(radius);
        }

        [Test]
        public void ASoldierOpensTheShutDoorBetweenItAndWhereItWasSent()
        {
            IShutWay shut = _way.FirstShutOnTheWay(DoorTestKit.Street, FarWest);

            Assert.IsTrue(shut.TryOpen(shut.StandPoint));
            Assert.AreEqual(DoorState.Open, _front.State);
            CollectionAssert.AreEqual(new[] { 3f }, _noises);
        }

        [Test]
        public void TheWayLeadsThroughOneShutDoorAfterAnother()
        {
            _inside.TryClose();

            IShutWay first = _way.FirstShutOnTheWay(DoorTestKit.Street, FarEast);
            Assert.Less(first.StandPoint.Z, 0f, "The front door comes first, from the street.");
            Assert.IsTrue(first.TryOpen(first.StandPoint));

            IShutWay second = _way.FirstShutOnTheWay(first.StandPoint, FarEast);
            Assert.Less(second.StandPoint.X, 4f, "Then the inside door, from the west room.");
            Assert.IsTrue(second.TryOpen(second.StandPoint));
            Assert.AreEqual(DoorState.Open, _inside.State);
            Assert.IsNull(_way.FirstShutOnTheWay(second.StandPoint, FarEast));
        }

        [Test]
        public void ADoorOutOfReachStaysShut()
        {
            IShutWay shut = _way.FirstShutOnTheWay(new Vector3(1.5f, 0f, -4f), FarWest);

            Assert.IsFalse(shut.TryOpen(new Vector3(1.5f, 0f, -4f)));
            Assert.AreEqual(DoorState.Closed, _front.State);
            Assert.IsEmpty(_noises);
        }

        [Test]
        public void ADoorNotOnTheWayIsLeftAlone()
        {
            Assert.IsNull(_way.FirstShutOnTheWay(DoorTestKit.Hall, FarWest));
        }

        [Test]
        public void ABarricadeStillStopsTheSoldier()
        {
            _front.Barricade();

            Assert.IsNull(_way.FirstShutOnTheWay(DoorTestKit.Street, FarWest));
            Assert.IsTrue(_front.IsShut);
        }

        // Straight lines within the street, the west room and the east room; nothing joins them but the doors.
        private float WalkMetres(Vector3 from, Vector3 to)
        {
            bool isSameArea = AreaOf(from) == AreaOf(to);
            bool isThroughOpenInsideDoor = !_inside.IsShut && AreaOf(from) > 0 && AreaOf(to) > 0;
            bool isThroughOpenFrontDoor = !_front.IsShut && AreaOf(from) < 2 && AreaOf(to) < 2;
            return isSameArea || isThroughOpenInsideDoor || isThroughOpenFrontDoor
                ? Vector3.Distance(from, to)
                : float.PositiveInfinity;
        }

        private static int AreaOf(Vector3 point)
        {
            if (point.Z < 0f)
            {
                return 0;
            }

            return point.X < 4f ? 1 : 2;
        }
    }
}

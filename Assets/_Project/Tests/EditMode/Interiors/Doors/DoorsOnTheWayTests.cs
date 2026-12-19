using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class DoorsOnTheWayTests
    {
        private static readonly Vector3 FarInside = new Vector3(2f, 0f, 5f);

        private HouseDoors _doors;
        private Door _front;
        private DoorsOnTheWay _way;
        private List<float> _noises;

        [SetUp]
        public void SetUp()
        {
            _doors = DoorTestKit.Doors(new DoorSettings().WithUse(1.5f, 3f, 0.5f));
            _front = DoorTestKit.Front(_doors);
            _way = new DoorsOnTheWay(_doors, point => 0);
            _noises = new List<float>();
            _way.NoiseMade += (point, radius) => _noises.Add(radius);
        }

        [Test]
        public void ASoldierOpensTheShutDoorBetweenItAndWhereItWasSent()
        {
            Assert.IsTrue(_way.TryOpenWay(DoorTestKit.Street, FarInside));
            Assert.AreEqual(DoorState.Open, _front.State);
            CollectionAssert.AreEqual(new[] { 3f }, _noises);
        }

        [Test]
        public void DoorsOutOfReachOrNotInTheWayStayShut()
        {
            Assert.IsFalse(_way.TryOpenWay(DoorTestKit.Hall, FarInside), "The goal is on the soldier's own side.");
            Assert.IsFalse(_way.TryOpenWay(new Vector3(1.5f, 0f, -4f), FarInside), "Too far from the door.");
            Assert.AreEqual(DoorState.Closed, _front.State);
            Assert.IsEmpty(_noises);
        }

        [Test]
        public void ABarricadeStillStopsTheSoldier()
        {
            _front.Barricade();
            Assert.IsFalse(_way.TryOpenWay(DoorTestKit.Hall, new Vector3(1.5f, 0f, -6f)));
            Assert.IsTrue(_front.IsShut);
        }
    }
}

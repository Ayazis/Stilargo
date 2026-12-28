using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Scenarios;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class EscapeRouteTests
    {
        private const float Clearance = 2.5f;

        [Test]
        public void AWayPastAHunterIsRuledOutAlsoBetweenItsCorners()
        {
            var route = new EscapeRoute(new[] { Vector3.Zero, Vector3.UnitX * 10f });
            Assert.IsFalse(route.AvoidsAll(new[] { new Vector3(5f, 0f, 1f) }, Clearance));
            Assert.IsTrue(route.AvoidsAll(new[] { new Vector3(5f, 0f, 3f) }, Clearance));
        }

        [Test]
        public void AHunterAtArmsLengthLeavesTheWayAwayFromItOpen()
        {
            var hunters = new[] { Vector3.UnitX * -1f };
            Assert.IsTrue(new EscapeRoute(new[] { Vector3.Zero, Vector3.UnitX * 10f }).AvoidsAll(hunters, Clearance));
            Assert.IsFalse(new EscapeRoute(new[] { Vector3.Zero, Vector3.UnitX * -10f }).AvoidsAll(hunters, Clearance));
        }

        [Test]
        public void AHunterOnTheFloorBelowIsNoObstacle()
        {
            var route = new EscapeRoute(new[] { Vector3.Zero, Vector3.UnitX * 10f });
            Assert.IsTrue(route.AvoidsAll(new[] { new Vector3(5f, -3.5f, 0f) }, Clearance));
        }

        [Test]
        public void OneHunterInTheWayIsEnough()
        {
            var route = new EscapeRoute(new[] { Vector3.Zero, Vector3.UnitX * 10f });
            Assert.IsFalse(route.AvoidsAll(new[] { Vector3.UnitX * -5f, Vector3.UnitX * 8f }, Clearance));
        }
    }
}

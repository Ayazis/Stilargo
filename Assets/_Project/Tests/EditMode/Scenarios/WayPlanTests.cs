using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using Stilargo.Core.Scenarios;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class WayPlanTests
    {
        private static readonly Vector2 Home = new Vector2(20f, 10f);
        private static readonly Vector2 Pharmacy = new Vector2(20f, 70f);

        private WaySettings _settings;
        private WayPlan _way;

        [SetUp]
        public void SetUp()
        {
            _settings = new WaySettings().WithClearance(10f).WithThickets(8f, 5f, 1.5f).WithPatrols(3, 12f);
            _way = new WayPlan(_settings, Home, Pharmacy);
        }

        [Test]
        public void ThicketsCoverTheStraightLineAndStayClearOfTheHouses()
        {
            IReadOnlyList<GroundRect> thickets = _way.Thickets();
            Assert.AreEqual(6, thickets.Count);
            Assert.IsTrue(thickets.All(thicket => thicket.MinX < Home.X && thicket.MaxX > Home.X));
            Assert.IsTrue(thickets.All(thicket => thicket.MinZ >= 19f && thicket.MaxZ <= 61f));
        }

        [Test]
        public void TheyStandLeftAndRightInTurn()
        {
            float[] middles = _way.Thickets().Select(thicket => (thicket.MinX + thicket.MaxX) / 2f).ToArray();
            for (int index = 1; index < middles.Length; index++)
            {
                Assert.Less((middles[index] - Home.X) * (middles[index - 1] - Home.X), 0f);
            }
        }

        [Test]
        public void PatrolsWalkAcrossTheWayBetweenTheThickets()
        {
            IReadOnlyList<GroundRect> thickets = _way.Thickets();
            foreach ((Vector2 from, Vector2 to) in _way.Patrols())
            {
                Assert.AreEqual(12f, Vector2.Distance(from, to), 0.01f);
                Assert.AreEqual(from.Y, to.Y, 0.01f);
                Assert.IsFalse(thickets.Any(thicket => from.Y > thicket.MinZ && from.Y < thicket.MaxZ));
            }

            Assert.AreEqual(3, _way.Patrols().Count);
        }

        [Test]
        public void HousesTooCloseTogetherLeaveNoRoom()
        {
            var way = new WayPlan(_settings, Home, Home + (Vector2.UnitY * 15f));
            Assert.IsEmpty(way.Thickets());
            Assert.IsEmpty(way.Patrols());
        }

        [Test]
        public void NobodySeesThroughAThicket()
        {
            var grid = new VisibilityGrid(40, 40, 0.5f);
            grid.UseSightBlocker(new ThicketSightBlocker(new OpenGround(), new[] { new GroundRect(5f, 9f, 10f, 10.5f) }, 2.2f, 0.5f));
            Assert.IsFalse(grid.HasLineOfSight(new WorldPoint(7f, 5f), new WorldPoint(7f, 15f), 1.7f));
            Assert.IsTrue(grid.HasLineOfSight(new WorldPoint(3f, 5f), new WorldPoint(3f, 15f), 1.7f));
        }

        private sealed class OpenGround : ISightBlocker
        {
            public float ObstacleHeightAt(int cellX, int cellY)
            {
                return 0f;
            }
        }
    }
}

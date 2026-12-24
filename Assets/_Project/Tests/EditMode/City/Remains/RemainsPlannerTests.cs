using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.City.Remains;

namespace Stilargo.Tests.EditMode.City.Remains
{
    public sealed class RemainsPlannerTests
    {
        private const int Size = 20;
        private const float CellMetres = 2f;
        private const int StreetSouth = 8;
        private const int StreetNorth = 12;
        private static readonly GroundRect[] NothingKeptClear = Array.Empty<GroundRect>();

        [Test]
        public void HouseFront_LiesOutsideTheFrontAndClearOfTheDoor()
        {
            IReadOnlyList<RemainsSpot> spots = Plan(Group(RemainsPlace.HouseFront));

            Assert.IsNotEmpty(spots);
            foreach (RemainsSpot spot in spots)
            {
                Assert.AreEqual((StreetSouth * CellMetres) + 1f, spot.Pose.Z, 0.001f, "one metre onto the street");
                Assert.Greater(Math.Abs(spot.Pose.X - 10f), 1f, "beside the door in the middle");
                Assert.IsTrue(spot.Pose.X >= 0f && spot.Pose.X <= 20f, "along its own house");
            }
        }

        [Test]
        public void HouseFront_KeepsItsDistanceFromAWallThatStandsPastThePlot()
        {
            var walls = new Dictionary<GridPosition, Footprint> { { new GridPosition(0, 0), new Footprint(-1f, -1f, 21f, 17.5f) } };
            RemainsSettings settings = new RemainsSettings().WithGroups(new[] { Group(RemainsPlace.HouseFront) });

            IReadOnlyList<RemainsSpot> spots = new RemainsPlanner(settings).Plan(new RemainsSite(Town(), NothingKeptClear).WithWalls(walls), 3);

            Assert.IsNotEmpty(spots);
            Assert.IsTrue(spots.All(spot => Math.Abs(spot.Pose.Z - 18.5f) < 0.001f), "one metre from the wall, not from the plot");
        }

        [Test]
        public void StreetSide_LiesOnTheStreet()
        {
            IReadOnlyList<RemainsSpot> spots = Plan(Group(RemainsPlace.StreetSide));

            Assert.IsNotEmpty(spots);
            Assert.IsTrue(spots.All(spot => Town().IsRoadAt(spot.Pose.X, spot.Pose.Z)));
        }

        [Test]
        public void OpenGround_LiesOnTheMeadowOnly()
        {
            IReadOnlyList<RemainsSpot> spots = Plan(Group(RemainsPlace.OpenGround));

            Assert.IsNotEmpty(spots);
            Assert.IsTrue(spots.All(spot => spot.Pose.Z >= StreetNorth * CellMetres));
        }

        [Test]
        public void CanalBank_LiesInTheWaterAlongTheBanks()
        {
            RemainsSettings settings = new RemainsSettings().WithGroups(new[] { Group(RemainsPlace.CanalBank) });
            var water = new GroundRect(0f, 26f, 40f, 36f);

            IReadOnlyList<RemainsSpot> spots = new RemainsPlanner(settings).Plan(new RemainsSite(Town(), NothingKeptClear).WithCanal(water), 3);

            Assert.IsNotEmpty(spots);
            Assert.IsTrue(spots.All(spot => spot.Pose.Z == 27f || spot.Pose.Z == 35f), "one metre from either bank");
        }

        [Test]
        public void CanalBank_WithoutACanal_PlansNothing()
        {
            Assert.IsEmpty(Plan(Group(RemainsPlace.CanalBank)));
        }

        [Test]
        public void LongThing_NeedsAStraightStreetSide()
        {
            Assert.IsNotEmpty(Plan(Group(RemainsPlace.StreetSide).AsLongAs(11f)));
            Assert.IsEmpty(Plan(Group(RemainsPlace.StreetSide).AsLongAs(60f)), "longer than the street");
        }

        [Test]
        public void OpenGround_KeepsToItsUses()
        {
            Assert.IsNotEmpty(Plan(Group(RemainsPlace.OpenGround).OnlyOn(new[] { PlotUse.Meadow })));
            Assert.IsEmpty(Plan(Group(RemainsPlace.OpenGround).OnlyOn(new[] { PlotUse.Field })));
        }

        [Test]
        public void Roof_StandsOnTheRidgeAndAlongIt()
        {
            // A roof with its ridge along z = 8, falling away to both sides.
            RemainsSite site = new RemainsSite(Town(), NothingKeptClear).WithRoofs((x, z) => 9f - Math.Abs(z - 8f), Array.Empty<GroundPose>());
            RemainsSettings settings = new RemainsSettings().WithGroups(new[] { Group(RemainsPlace.Roof) });

            IReadOnlyList<RemainsSpot> spots = new RemainsPlanner(settings).Plan(site, 3);

            Assert.IsNotEmpty(spots);
            Assert.IsTrue(spots.All(spot => spot.Pose.Z == 8f && spot.Pose.HeightMetres == 9f && spot.Pose.YawDegrees % 180f == 0f));
        }

        [Test]
        public void Chimney_StandsOnItsTop()
        {
            GroundPose top = new GroundPose(5f, 4f, 0f).RaisedTo(12f);
            RemainsSite site = new RemainsSite(Town(), NothingKeptClear).WithRoofs((x, z) => float.NaN, new[] { top });
            RemainsSettings settings = new RemainsSettings().WithGroups(new[] { Group(RemainsPlace.Chimney) });

            Assert.AreEqual(12f, new RemainsPlanner(settings).Plan(site, 3).Single().Pose.HeightMetres);
        }

        [Test]
        public void Quayside_LiesOnTheStreetBesideTheWater()
        {
            var water = new GroundRect(0f, 23f, 40f, 36f);
            RemainsSettings settings = new RemainsSettings().WithGroups(new[] { Group(RemainsPlace.Quayside) });

            IReadOnlyList<RemainsSpot> spots = new RemainsPlanner(settings).Plan(new RemainsSite(Town(), NothingKeptClear).WithCanal(water), 3);

            Assert.IsNotEmpty(spots);
            Assert.IsTrue(spots.All(spot => spot.Pose.Z == 22f), "one metre from the water on the street side; the meadow is no quay");
            Assert.IsTrue(spots.All(spot => Math.Abs(spot.Pose.YawDegrees - 90f) < 10f), "turned to the water, which lies north of this quay");
        }

        [Test]
        public void Spacing_HoldsWithinAGroup()
        {
            List<RemainsSpot> spots = Plan(Group(RemainsPlace.OpenGround, "large", 6f)).ToList();

            Assert.Greater(spots.Count, 1);
            Assert.IsTrue(spots.All(spot => spots.All(other => other.Pose.Equals(spot.Pose) || other.Pose.DistanceTo(spot.Pose) >= 6f)));
        }

        [Test]
        public void OtherGroups_ComeAsCloseAsTheRoomTheyTakeUp()
        {
            RemainsGroup large = Group(RemainsPlace.OpenGround, "large", 6f).TakingUp(2f);
            RemainsGroup small = Group(RemainsPlace.OpenGround, "small", 1f).TakingUp(0.5f);
            IReadOnlyList<RemainsSpot> spots = Plan(large, small);
            List<float> distances = spots.Where(spot => spot.Group == small)
                .Select(spot => spots.Where(other => other.Group == large).Min(other => other.Pose.DistanceTo(spot.Pose))).ToList();

            Assert.GreaterOrEqual(distances.Min(), 2.5f);
            Assert.Less(distances.Min(), 6f, "The spacing within a group says nothing about other groups.");
        }

        [Test]
        public void KeptClear_StaysClear()
        {
            RemainsSettings settings = new RemainsSettings().WithClearance(4f).WithGroups(new[] { Group(RemainsPlace.OpenGround) });
            var clear = new GroundRect(10f, 24f, 20f, 40f);

            IReadOnlyList<RemainsSpot> spots = new RemainsPlanner(settings).Plan(new RemainsSite(Town(), new[] { clear }), 3);

            Assert.IsNotEmpty(spots);
            Assert.IsTrue(spots.All(spot => spot.Pose.DistanceTo(clear) >= 4f));
        }

        [Test]
        public void SameSeed_GivesTheSamePlan()
        {
            RemainsGroup group = Group(RemainsPlace.OpenGround);

            CollectionAssert.AreEqual(Plan(group).Select(spot => (spot.Model, spot.Pose.X, spot.Pose.Z)), Plan(group).Select(spot => (spot.Model, spot.Pose.X, spot.Pose.Z)));
        }

        [Test]
        public void Disabled_PlansNothing()
        {
            RemainsSettings settings = new RemainsSettings().WithGroups(new[] { Group(RemainsPlace.OpenGround) }).Disabled();

            Assert.IsEmpty(new RemainsPlanner(settings).Plan(new RemainsSite(Town(), NothingKeptClear), 3));
        }

        private static IReadOnlyList<RemainsSpot> Plan(params RemainsGroup[] groups)
        {
            return new RemainsPlanner(new RemainsSettings().WithGroups(groups)).Plan(new RemainsSite(Town(), NothingKeptClear), 3);
        }

        private static RemainsGroup Group(RemainsPlace place, string name = "group", float spacingMetres = 1f)
        {
            return new RemainsGroup(name, place, new[] { "First", "Second" }).Strewn(1f, 1f, spacingMetres);
        }

        // A house whose front faces north onto a street four cells wide, with a meadow across it.
        private static CityLayout Town()
        {
            var grid = new CityGrid(Size, Size, CellMetres);
            for (int y = StreetSouth; y < StreetNorth; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    grid.MarkRoad(new GridPosition(x, y));
                }
            }

            Plot house = new Plot(new GridRect(new GridPosition(0, 0), 10, StreetSouth), 2).Styled(HouseStyle.Row, Facing.North);
            var meadow = new Plot(new GridRect(new GridPosition(0, StreetNorth), Size, Size - StreetNorth), 1, PlotUse.Meadow);
            return new CityLayout(grid, Array.Empty<GridRect>(), new[] { house, meadow });
        }
    }
}

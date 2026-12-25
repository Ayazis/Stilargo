using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.City.Ground;
using Stilargo.Core.City.Growth;
using Stilargo.Core.City.Remains;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class MeadowPlannerTests
    {
        private const int Size = 40;
        private const float CellMetres = 2f;
        private const int StreetSouth = 16;
        private const int StreetNorth = 24;

        [Test]
        public void Grass_StandsOnGreenGroundOnly()
        {
            GroundWearPlan ground = Ground();

            IReadOnlyList<MeadowSpot> spots = Plan(ground);

            Assert.Greater(spots.Count, 100);
            Assert.IsTrue(spots.All(spot => ground.Nearest(spot.Middle.X, spot.Middle.Z).Grass >= MeadowSettings.DefaultLeastGrass));
        }

        [Test]
        public void Water_StaysOpen()
        {
            var canal = new GroundRect(0f, 55f, 80f, 65f);

            IReadOnlyList<MeadowSpot> spots = new MeadowPlanner(new MeadowSettings()).Plan(new MeadowSite(Ground(), new[] { canal }, Array.Empty<GroundPose>()), 3);

            Assert.IsNotEmpty(spots);
            Assert.IsFalse(spots.Any(spot => canal.Contains(spot.Middle.X, spot.Middle.Z)));
        }

        [Test]
        public void MostOfTheMeadow_IsTall()
        {
            IReadOnlyList<MeadowSpot> spots = Plan(Ground());

            Assert.Greater(spots.Count(spot => spot.Tile != MeadowTile.Short), spots.Count / 2);
            Assert.IsTrue(spots.Any(spot => spot.Tile == MeadowTile.Short), "paths are trodden through it");
        }

        [Test]
        public void OldThings_KeepShortGrassRoundThem()
        {
            var thing = new GroundPose(40f, 66f, 0f);

            IEnumerable<MeadowSpot> beside = Plan(Ground(), thing).Where(spot => spot.Middle.DistanceTo(thing) < MeadowSettings.DefaultPropClearanceMetres * 0.5f);

            Assert.IsTrue(beside.All(spot => spot.Tile == MeadowTile.Short));
        }

        [Test]
        public void Heights_StayWithinTheirVariation()
        {
            Assert.IsTrue(Plan(Ground()).All(spot => Math.Abs(spot.HeightScale - 1f) <= MeadowSettings.DefaultHeightVariation + 0.001f));
        }

        [Test]
        public void SameSeed_GivesTheSameMeadow()
        {
            CollectionAssert.AreEqual(Plan(Ground()).Select(spot => (spot.Tile, spot.Middle.X)), Plan(Ground()).Select(spot => (spot.Tile, spot.Middle.X)));
        }

        [Test]
        public void Disabled_PlansNothing()
        {
            Assert.IsEmpty(new MeadowPlanner(new MeadowSettings().Enabled(false)).Plan(new MeadowSite(Ground(), Array.Empty<GroundRect>(), Array.Empty<GroundPose>()), 3));
        }

        [Test]
        public void ShippedConfig_Loads()
        {
            Assert.DoesNotThrow(() => MeadowConfig.Load());
        }

        private static IReadOnlyList<MeadowSpot> Plan(GroundWearPlan ground, params GroundPose[] things)
        {
            return new MeadowPlanner(new MeadowSettings()).Plan(new MeadowSite(ground, Array.Empty<GroundRect>(), things), 3);
        }

        // A house, a wide street and a meadow, from south to north.
        private static GroundWearPlan Ground()
        {
            var grid = new CityGrid(Size, Size, CellMetres);
            for (int index = StreetSouth * Size; index < StreetNorth * Size; index++)
            {
                grid.MarkRoad(new GridPosition(index % Size, index / Size));
            }

            var plots = new[]
            {
                new Plot(new GridRect(new GridPosition(0, 0), Size, StreetSouth), 2),
                new Plot(new GridRect(new GridPosition(0, StreetNorth), Size, Size - StreetNorth), 1, PlotUse.Meadow)
            };
            return new GroundWearPlanner(new GroundWearSettings()).Plan(new CityLayout(grid, Array.Empty<GridRect>(), plots), Array.Empty<GroundRect>(), 3);
        }
    }
}

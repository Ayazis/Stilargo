using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.City.Ground;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class KerbPlannerTests
    {
        private const int Seed = 42;
        private const int Variants = 4;

        private CityLayout _layout;

        [OneTimeSetUp]
        public void PlanTheShippedTown()
        {
            _layout = new CanalTownGenerator(Seed, TownConfig.Load().CanalTown).Generate().Layout;
        }

        [Test]
        public void EveryKerb_HasStreetOnItsStreetSide()
        {
            List<KerbSpot> kerbs = new KerbPlanner(1f, Variants).Plan(_layout, Seed);

            CollectionAssert.IsNotEmpty(kerbs);
            Assert.IsTrue(kerbs.All(HasStreetInFront));
        }

        [Test]
        public void KeptShare_LosesAboutTheRest()
        {
            int all = new KerbPlanner(1f, Variants).Plan(_layout, Seed).Count;
            int half = new KerbPlanner(0.5f, Variants).Plan(_layout, Seed).Count;

            Assert.That(half, Is.InRange(all * 0.35f, all * 0.65f));
            Assert.IsEmpty(new KerbPlanner(0f, Variants).Plan(_layout, Seed));
        }

        [Test]
        public void NoModels_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new KerbPlanner(1f, 0));
        }

        private bool HasStreetInFront(KerbSpot spot)
        {
            const float Ahead = 0.5f;
            float east = spot.TowardStreet == Facing.East ? Ahead : spot.TowardStreet == Facing.West ? -Ahead : 0f;
            float north = spot.TowardStreet == Facing.North ? Ahead : spot.TowardStreet == Facing.South ? -Ahead : 0f;
            return _layout.IsRoadAt(spot.EastMetres + east, spot.NorthMetres + north);
        }
    }
}

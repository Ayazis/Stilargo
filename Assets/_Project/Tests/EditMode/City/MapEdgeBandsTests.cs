using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class MapEdgeBandsTests
    {
        private const float Band = 10f;

        private static readonly GroundRect Map = new GroundRect(0f, 0f, 100f, 60f);

        [TestCase(-5f, 30f)]
        [TestCase(105f, 30f)]
        [TestCase(50f, -5f)]
        [TestCase(50f, 65f)]
        [TestCase(-5f, -5f)]
        [TestCase(105f, 65f)]
        public void Around_CoversEveryPointJustOffTheMap(float x, float z)
        {
            IReadOnlyList<GroundRect> bands = MapEdgeBands.Around(Map, Band);

            Assert.IsTrue(bands.Any(band => band.Contains(x, z)));
        }

        [TestCase(0.5f, 0.5f)]
        [TestCase(50f, 30f)]
        [TestCase(99.5f, 59.5f)]
        public void Around_LeavesTheMapItselfFree(float x, float z)
        {
            IReadOnlyList<GroundRect> bands = MapEdgeBands.Around(Map, Band);

            Assert.IsFalse(bands.Any(band => band.Contains(x, z)));
        }

        [Test]
        public void Around_RejectsANonPositiveBand()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MapEdgeBands.Around(Map, 0f));
        }
    }
}

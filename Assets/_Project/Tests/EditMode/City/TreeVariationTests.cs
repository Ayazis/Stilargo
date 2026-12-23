using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class TreeVariationTests
    {
        private const float StreetTreeSpacingMetres = 16f;
        private const int StreetTrees = 50;

        [Test]
        public void SameSpot_AlwaysGetsTheSameTree()
        {
            var first = new TreeVariation(new VegetationSettings());
            var second = new TreeVariation(new VegetationSettings());

            Assert.AreEqual(first.HeadingDegrees(12.5f, 80f), second.HeadingDegrees(12.5f, 80f));
            Assert.AreEqual(first.Scale(12.5f, 80f), second.Scale(12.5f, 80f));
        }

        [Test]
        public void Scale_StaysWithinTheVariationAndUsesMostOfIt()
        {
            var variation = new TreeVariation(new VegetationSettings().WithTreeSizeVariation(0.2f));

            List<float> scales = AlongAStreet(variation.Scale);

            Assert.That(scales, Is.All.InRange(0.8f, 1.2f));
            Assert.That(scales.Max() - scales.Min(), Is.GreaterThan(0.25f));
        }

        [Test]
        public void Headings_AreSpreadAllTheWayRound()
        {
            var variation = new TreeVariation(new VegetationSettings());

            List<float> headings = AlongAStreet(variation.HeadingDegrees);

            Assert.That(headings, Is.All.InRange(0f, 360f));
            Assert.AreEqual(4, headings.Select(heading => (int)(heading / 90.01f)).Distinct().Count(), "every quarter turn is used");
        }

        [Test]
        public void NoVariation_KeepsTheModelsSize()
        {
            var variation = new TreeVariation(new VegetationSettings().WithTreeSizeVariation(0f));

            Assert.That(AlongAStreet(variation.Scale), Is.All.EqualTo(1f));
        }

        private static List<float> AlongAStreet(System.Func<float, float, float> valueAt)
        {
            return Enumerable.Range(0, StreetTrees).Select(index => valueAt(index * StreetTreeSpacingMetres, 42f)).ToList();
        }
    }
}

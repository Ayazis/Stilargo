using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class HouseVariantPickerTests
    {
        private static readonly HouseVariant[] Variants =
        {
            new HouseVariant(6f, 3),
            new HouseVariant(6f, 4),
            new HouseVariant(8f, 3),
            new HouseVariant(8f, 3),
            new HouseVariant(10f, 4),
        };

        [Test]
        public void Pick_PrefersTheSameFrontageAndStoreys()
        {
            int index = HouseVariantPicker.Pick(Variants, new HouseVariant(6f, 4), 7);

            Assert.That(index, Is.EqualTo(1));
        }

        [Test]
        public void Pick_TakesTheNearestFrontageWhenNoneMatches()
        {
            int index = HouseVariantPicker.Pick(Variants, new HouseVariant(12f, 3), 0);

            Assert.That(index, Is.EqualTo(4));
        }

        [Test]
        public void Pick_SpreadsEqualFitsBySeed()
        {
            var picked = new HashSet<int>(Enumerable.Range(0, 10).Select(seed => HouseVariantPicker.Pick(Variants, new HouseVariant(8f, 3), seed)));

            Assert.That(picked, Is.EquivalentTo(new[] { 2, 3 }));
        }

        [Test]
        public void Pick_HandlesNegativeSeeds()
        {
            int index = HouseVariantPicker.Pick(Variants, new HouseVariant(8f, 3), -5);

            Assert.That(new[] { 2, 3 }, Does.Contain(index));
        }

        [Test]
        public void Pick_RejectsAnEmptyList()
        {
            Assert.Throws<ArgumentException>(() => HouseVariantPicker.Pick(Array.Empty<HouseVariant>(), new HouseVariant(8f, 3), 0));
        }
    }
}

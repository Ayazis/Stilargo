using System;
using NUnit.Framework;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class SoldierSettingsTests
    {
        [Test]
        public void New_HasValidDefaults()
        {
            var settings = new SoldierSettings();

            Assert.AreEqual(SoldierSettings.DefaultMaxLevel, settings.MaxLevel);
            Assert.LessOrEqual(settings.StartingLevelMax, settings.MaxLevel);
            Assert.IsNotEmpty(settings.NamePool);
        }

        [Test]
        public void WithMaxLevel_BelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierSettings().WithMaxLevel(0));
        }

        [Test]
        public void WithMaxLevel_BelowStartingMax_Throws()
        {
            var settings = new SoldierSettings().WithStartingLevels(0, 3);

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithMaxLevel(2));
        }

        [TestCase(-1, 2)]
        [TestCase(3, 2)]
        [TestCase(0, SoldierSettings.DefaultMaxLevel + 1)]
        public void WithStartingLevels_Invalid_Throws(int min, int max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierSettings().WithStartingLevels(min, max));
        }

        [TestCase(-0.1f, 0.9f)]
        [TestCase(0.1f, 1.5f)]
        [TestCase(float.NaN, 0.9f)]
        public void WithMarksmanship_Invalid_Throws(float perLevel, float max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierSettings().WithMarksmanship(perLevel, max));
        }

        [TestCase(-1f)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NaN)]
        public void WithSightPerReconLevel_Invalid_Throws(float metres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierSettings().WithSightPerReconLevel(metres));
        }

        [Test]
        public void WithNamePool_EmptyOrBlank_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SoldierSettings().WithNamePool(new string[0]));
            Assert.Throws<ArgumentException>(() => new SoldierSettings().WithNamePool(new[] { "Abel", " " }));
        }
    }
}

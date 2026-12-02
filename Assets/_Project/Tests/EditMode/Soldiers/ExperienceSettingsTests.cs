using System;
using NUnit.Framework;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class ExperienceSettingsTests
    {
        [Test]
        public void Defaults_CoverTheDefaultMaxLevel()
        {
            var settings = new ExperienceSettings();

            Assert.AreEqual(SoldierSettings.DefaultMaxLevel, settings.TotalExperiencePerLevel.Count);
        }

        [Test]
        public void ExperienceToAdvanceFrom_IsTheGapBetweenTotals()
        {
            var settings = new ExperienceSettings().WithTotalExperiencePerLevel(new[] { 20, 50, 100 });

            Assert.AreEqual(20, settings.ExperienceToAdvanceFrom(0));
            Assert.AreEqual(30, settings.ExperienceToAdvanceFrom(1));
            Assert.AreEqual(50, settings.ExperienceToAdvanceFrom(2));
        }

        [Test]
        public void ExperienceToAdvanceFrom_LastLevel_Throws()
        {
            var settings = new ExperienceSettings().WithTotalExperiencePerLevel(new[] { 20 });

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.ExperienceToAdvanceFrom(1));
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void WithCombatAwards_Negative_Throws(int perHit, int perKill, int perSighting)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExperienceSettings().WithCombatAwards(perHit, perKill, perSighting));
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void WithSupportAwards_Negative_Throws(int perRepair, int perFortification, int perHeal)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExperienceSettings().WithSupportAwards(perRepair, perFortification, perHeal));
        }

        [Test]
        public void WithTotalExperiencePerLevel_Empty_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExperienceSettings().WithTotalExperiencePerLevel(Array.Empty<int>()));
        }

        [Test]
        public void WithTotalExperiencePerLevel_NotIncreasing_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExperienceSettings().WithTotalExperiencePerLevel(new[] { 20, 20 }));
        }

        [Test]
        public void WithTotalExperiencePerLevel_ZeroFirst_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ExperienceSettings().WithTotalExperiencePerLevel(new[] { 0, 10 }));
        }

        [TestCase(0f, 1)]
        [TestCase(float.PositiveInfinity, 1)]
        [TestCase(float.NaN, 1)]
        [TestCase(1f, 0)]
        public void WithLevelUpNotices_Invalid_Throws(float seconds, int maxShown)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExperienceSettings().WithLevelUpNotices(seconds, maxShown));
        }
    }
}

using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class IvySettingsTests
    {
        private const int Seeds = 200;

        [Test]
        public void Defaults_ShowOneVariantWithLeafShadows()
        {
            var settings = new IvySettings();

            Assert.IsTrue(settings.IsShown);
            Assert.AreEqual(1, settings.VariantsInUse);
            Assert.IsTrue(settings.DoLeavesCastShadows);
        }

        [TestCase(0)]
        [TestCase(IvySettings.MaxVariants + 1)]
        public void Constructor_RejectsAVariantCountOutOfRange(int variants)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new IvySettings(true, variants, true));
        }

        [Test]
        public void VariantFor_GivesTheSameSeedTheSameVariant()
        {
            var settings = new IvySettings(true, IvySettings.MaxVariants, true);

            Assert.AreEqual(settings.VariantFor(1234), settings.VariantFor(1234));
        }

        [Test]
        public void VariantFor_SpreadsOverEveryVariantInUse()
        {
            var settings = new IvySettings(true, IvySettings.MaxVariants, true);

            int[] variants = Enumerable.Range(0, Seeds).Select(settings.VariantFor).Distinct().ToArray();

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, variants);
        }

        [Test]
        public void Config_DefaultsMatchTheSettings()
        {
            IvySettings settings = new IvyConfig().ToSettings();

            Assert.IsTrue(settings.IsShown);
            Assert.AreEqual(IvySettings.DefaultVariantsInUse, settings.VariantsInUse);
            Assert.IsTrue(settings.DoLeavesCastShadows);
        }
    }
}

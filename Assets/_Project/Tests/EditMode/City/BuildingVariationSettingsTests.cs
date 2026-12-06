using System;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class BuildingVariationSettingsTests
    {
        private static readonly LinearColor Red = new LinearColor(1f, 0f, 0f);
        private static readonly LinearColor Blue = new LinearColor(0f, 0f, 1f);

        private static BuildingVariationSettings TwoTintPlaster(bool isEnabled)
        {
            return new BuildingVariationSettings(isEnabled, new[] { new TintSlot("Plaster", new[] { Red, Blue }) });
        }

        [Test]
        public void SameSeed_GivesSameTint()
        {
            BuildingVariationSettings settings = TwoTintPlaster(true);

            settings.TryTintFor("PlasterOchre", 42, out LinearColor first);
            settings.TryTintFor("PlasterOchre", 42, out LinearColor second);

            Assert.AreEqual(first, second);
        }

        [Test]
        public void ManySeeds_UseEveryTint()
        {
            BuildingVariationSettings settings = TwoTintPlaster(true);
            bool sawRed = false;
            bool sawBlue = false;
            for (int x = 0; x < 20; x++)
            {
                settings.TryTintFor("Plaster", BuildingVariationSettings.SeedFor(new GridPosition(x, 3)), out LinearColor tint);
                sawRed |= tint.Equals(Red);
                sawBlue |= tint.Equals(Blue);
            }

            Assert.IsTrue(sawRed && sawBlue);
        }

        [Test]
        public void UnmatchedMaterial_GetsNoTint()
        {
            Assert.IsFalse(TwoTintPlaster(true).TryTintFor("Glass", 1, out _));
        }

        [Test]
        public void Disabled_GivesNoTint()
        {
            Assert.IsFalse(TwoTintPlaster(false).TryTintFor("Plaster", 1, out _));
        }

        [Test]
        public void DuplicatePrefixes_Throw()
        {
            var slot = new TintSlot("Roof", new[] { Red });
            Assert.Throws<ArgumentException>(() => new BuildingVariationSettings(true, new[] { slot, slot }));
        }

        [Test]
        public void ConfigWithBrokenTriples_IsInvalid()
        {
            var config = new BuildingVariationConfig();
            JsonUtility.FromJsonOverwrite("{ \"slots\": [ { \"materialPrefix\": \"Roof\", \"tintsLinearRgb\": [1, 1] } ] }", config);

            Assert.Throws<InvalidOperationException>(() => config.ToSettings());
        }

        [Test]
        public void ShippedFile_Loads()
        {
            Assert.IsTrue(BuildingVariationConfig.Load().IsEnabled);
        }
    }
}

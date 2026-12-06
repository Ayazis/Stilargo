using System;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class VegetationSettingsTests
    {
        [Test]
        public void Config_ReadsSpacings()
        {
            VegetationSettings settings = JsonUtility.FromJson<VegetationConfig>("{ \"parkTreeSpacingMetres\": 20, \"gardenSquareMetresPerTree\": 90 }").ToSettings();

            Assert.AreEqual(20f, settings.ParkTreeSpacingMetres);
            Assert.AreEqual(90f, settings.GardenSquareMetresPerTree);
        }

        [Test]
        public void Config_MissingKeys_KeepDefaults()
        {
            VegetationSettings settings = JsonUtility.FromJson<VegetationConfig>("{}").ToSettings();

            Assert.AreEqual(VegetationSettings.DefaultParkTreeSpacingMetres, settings.ParkTreeSpacingMetres);
        }

        [Test]
        public void Config_RejectsZeroSpacing()
        {
            var config = JsonUtility.FromJson<VegetationConfig>("{ \"parkTreeSpacingMetres\": 0 }");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings());
        }
    }
}

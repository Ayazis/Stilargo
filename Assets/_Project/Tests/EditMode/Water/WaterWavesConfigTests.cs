using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Core.Water;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Water
{
    public sealed class WaterWavesConfigTests
    {
        [Test]
        public void ShippedFile_IsValid()
        {
            WaterWavesSettings settings = WaterWavesConfig.Load();

            Assert.Less(settings.UltraCellMetres, settings.HighCellMetres);
            Assert.Greater(settings.SplashOf(SplashKind.Bottle).RadiusMetres, settings.SplashOf(SplashKind.Pebble).RadiusMetres);
        }

        [Test]
        public void Splash_InTheFileReplacesTheDefault()
        {
            var config = new WaterWavesConfig();
            JsonUtility.FromJsonOverwrite("{\"splashes\": [{\"kind\": \"bullet\", \"radiusMetres\": 0.9, \"depthMetres\": 0.1, \"droplets\": 3, \"spraySpeedMetresPerSecond\": 2}]}", config);

            WaterWavesSettings settings = config.ToSettings();

            Assert.AreEqual(0.9f, settings.SplashOf(SplashKind.Bullet).RadiusMetres);
            Assert.AreEqual(3, settings.SplashOf(SplashKind.Bullet).Droplets);
            Assert.AreEqual(new WaterWavesSettings().SplashOf(SplashKind.Pebble).RadiusMetres, settings.SplashOf(SplashKind.Pebble).RadiusMetres);
        }

        [TestCase("{\"depthMetres\": 0}")]
        [TestCase("{\"dampingPerSecond\": -1}")]
        [TestCase("{\"highCellMetres\": 0.001}")]
        [TestCase("{\"boatRockingDamping\": 2}")]
        [TestCase("{\"splashes\": [{\"kind\": \"whale\"}]}")]
        [TestCase("{\"splashes\": [{\"kind\": \"pebble\", \"radiusMetres\": 0.3, \"depthMetres\": 0.1, \"droplets\": -1}]}")]
        public void InvalidValues_NameTheFile(string json)
        {
            var config = new WaterWavesConfig();
            JsonUtility.FromJsonOverwrite(json, config);

            Assert.That(() => config.ToSettings(), Throws.InstanceOf<InvalidOperationException>().With.Message.Contains(WaterWavesConfig.FileName));
        }

        [Test]
        public void BasicWater_HasNoCells()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterWavesSettings().CellMetresFor(WaterQuality.Basic));
        }
    }
}

using System;
using NUnit.Framework;
using Stilargo.Core.Scenarios;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class PharmacyConfigTests
    {
        [Test]
        public void TheShippedFileMatchesTheDefaults()
        {
            PharmacySettings shipped = PharmacyConfig.Load();
            var defaults = new PharmacySettings();

            Assert.AreEqual(defaults.IsEnabled, shipped.IsEnabled);
            Assert.AreEqual(defaults.StartHealthFraction, shipped.StartHealthFraction);
            Assert.AreEqual(defaults.Finds.BandageRoomNumber, shipped.Finds.BandageRoomNumber);
            Assert.AreEqual(defaults.Finds.KnifeRoomNumber, shipped.Finds.KnifeRoomNumber);
            Assert.AreEqual(defaults.CompanionRoomNumber, shipped.CompanionRoomNumber);
            Assert.AreEqual(defaults.CompanionSecondsPerStage, shipped.CompanionSecondsPerStage);
            Assert.AreEqual(defaults.MutantInspectSeconds, shipped.MutantInspectSeconds);
            Assert.AreEqual(defaults.Way.PatrolCount, shipped.Way.PatrolCount);
            Assert.AreEqual(defaults.Way.ThicketHeightMetres, shipped.Way.ThicketHeightMetres);
            Assert.AreEqual(defaults.Flashlight.VisibilityMultiplier, shipped.Flashlight.VisibilityMultiplier);
            Assert.AreEqual(defaults.Tutorial.IsEnabled, shipped.Tutorial.IsEnabled);
            Assert.AreEqual(defaults.Tutorial.OptionalHintSeconds, shipped.Tutorial.OptionalHintSeconds);
            Assert.AreEqual(defaults.Siege.WaveCount, shipped.Siege.WaveCount);
            Assert.AreEqual(defaults.Siege.HoldSeconds, shipped.Siege.HoldSeconds);
            Assert.AreEqual(defaults.Windows.HitPoints, shipped.Windows.HitPoints);
            Assert.AreEqual(defaults.Windows.BarricadeHitPoints, shipped.Windows.BarricadeHitPoints);
            Assert.AreEqual(defaults.Windows.ClimberShare, shipped.Windows.ClimberShare);
            Assert.AreEqual(defaults.Windows.ClimbSeconds, shipped.Windows.ClimbSeconds);
            Assert.AreEqual(defaults.Windows.ClimbNoiseMetres, shipped.Windows.ClimbNoiseMetres);
            Assert.AreEqual(defaults.Windows.BoardedDetourMetres, shipped.Windows.BoardedDetourMetres);
            Assert.AreEqual(defaults.Windows.CrowdDetourMetres, shipped.Windows.CrowdDetourMetres);
            Assert.AreEqual(defaults.Scavenger.TradeSupplies, shipped.Scavenger.TradeSupplies);
        }

        [Test]
        public void AWindowThatHoldsNothingIsRefused()
        {
            var config = JsonUtility.FromJson<PharmacyConfig>("{ \"windows\": { \"hitPoints\": 0 } }");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings());
        }

        [Test]
        public void TheSameRoomForBandagesAndKnifeIsRefused()
        {
            var config = JsonUtility.FromJson<PharmacyConfig>("{ \"bandageRoomNumber\": 2, \"knifeRoomNumber\": 2 }");

            var error = Assert.Throws<InvalidOperationException>(() => config.ToSettings());
            StringAssert.Contains(PharmacyConfig.FileName, error.Message);
        }
    }
}

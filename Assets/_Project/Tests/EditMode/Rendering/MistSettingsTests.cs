using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class MistSettingsTests
    {
        [Test]
        public void ShippedConfigs_Load()
        {
            Assert.DoesNotThrow(() => MistConfig.Load());
            Assert.DoesNotThrow(() => CloudShadowsConfig.Load());
            Assert.DoesNotThrow(() => AirLifeConfig.Load());
        }

        [Test]
        public void Mist_WithoutHeight_IsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MistSettings().OverCanal(16f, 0f, 5f));
        }

        [Test]
        public void CloudShadow_DarkerThanBlack_IsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CloudShadowSettings().With(1.1f, 150f, 2f));
        }

        [Test]
        public void Haze_WithLitAir_KeepsItsColour()
        {
            EveningHaze haze = new EveningHaze(new LinearColor(0.1f, 0.2f, 0.3f), 9000f).WithLitAir(90f, 0.45f);

            Assert.AreEqual(9000f, haze.Nits);
            Assert.AreEqual(0.2f, haze.Color.G);
            Assert.AreEqual(90f, haze.LitAirMetres);
        }

        [Test]
        public void SavedEvening_KeepsItsLitAir()
        {
            var evening = new EveningLight(12f, 1000f, 1f).WithHaze(EveningHaze.Default.WithLitAir(75f, 0.2f));

            Assert.AreEqual(75f, EveningLightEntry.From(evening).ToEvening().Haze.LitAirMetres);
        }
    }
}

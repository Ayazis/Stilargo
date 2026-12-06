using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class WaterSettingsTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Defaults_AreUntessellatedAndMurky()
        {
            var settings = new WaterSettings();

            Assert.IsFalse(settings.IsTessellated);
            Assert.AreEqual(WaterSettings.DefaultScatteringColor, settings.ScatteringColor);
            Assert.Less(settings.RefractionColor.B, settings.RefractionColor.G, "Blue should be absorbed first.");
        }

        [Test]
        public void ConfigDefaults_MatchTheSettingsDefaults()
        {
            WaterSettings settings = new WaterConfig().ToSettings();

            Assert.AreEqual(WaterSettings.DefaultRefractionColor, settings.RefractionColor);
            Assert.AreEqual(WaterSettings.DefaultAbsorptionDistanceMetres, settings.AbsorptionDistanceMetres, Tolerance);
            Assert.AreEqual(WaterSettings.DefaultCanalAgitationRepetitionSizeMetres, settings.CanalAgitationRepetitionSizeMetres, Tolerance);
            Assert.AreEqual(WaterSettings.DefaultPondRippleWindSpeedKilometresPerHour, settings.PondRippleWindSpeedKilometresPerHour, Tolerance);
        }

        [Test]
        public void ShippedFile_Loads()
        {
            Assert.DoesNotThrow(() => WaterConfig.Load());
        }

        [Test]
        public void ConfigFromJson_ReadsColoursAndCanalAgitation()
        {
            var config = new WaterConfig();
            JsonUtility.FromJsonOverwrite(
                "{ \"scatteringColorLinear\": [0.1, 0.2, 0.3], \"canalAgitationWindSpeedKilometresPerHour\": 12, \"maxTessellationFactor\": 2 }", config);

            WaterSettings settings = config.ToSettings();

            Assert.AreEqual(new LinearColor(0.1f, 0.2f, 0.3f), settings.ScatteringColor);
            Assert.AreEqual(12f, settings.CanalAgitationWindSpeedKilometresPerHour, Tolerance);
            Assert.IsTrue(settings.IsTessellated);
        }

        [TestCase("{ \"refractionColorLinear\": [0.5, 0.5] }")]
        [TestCase("{ \"refractionColorLinear\": [0.5, 0.5, 1.5] }")]
        [TestCase("{ \"absorptionDistanceMetres\": 0 }")]
        [TestCase("{ \"canalAgitationRepetitionSizeMetres\": 500 }")]
        public void ConfigWithInvalidValue_FailsNamingTheFile(string json)
        {
            var config = new WaterConfig();
            JsonUtility.FromJsonOverwrite(json, config);

            var exception = Assert.Throws<InvalidOperationException>(() => config.ToSettings());
            StringAssert.Contains(WaterConfig.FileName, exception.Message);
        }

        [TestCase(0f, 0.4f)]
        [TestCase(101f, 0.4f)]
        [TestCase(float.NaN, 0.4f)]
        [TestCase(1f, 4f)]
        [TestCase(1f, -0.1f)]
        public void Clarity_OutOfRange_Throws(float absorptionMetres, float refractionMetres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterSettings().WithClarity(absorptionMetres, refractionMetres));
        }

        [TestCase(1.1f, 0.8f)]
        [TestCase(0.9f, -0.1f)]
        public void Smoothness_OutsideZeroToOne_Throws(float near, float far)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterSettings().WithSmoothness(near, far));
        }

        [TestCase(51f, 60f, 0f)]
        [TestCase(5f, 20f, 0f)]
        [TestCase(5f, 151f, 0f)]
        [TestCase(5f, 60f, -1f)]
        public void CanalAgitation_OutOfRange_Throws(float windKilometresPerHour, float repetitionMetres, float currentKilometresPerHour)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new WaterSettings().WithCanalAgitation(windKilometresPerHour, repetitionMetres, currentKilometresPerHour));
        }

        [TestCase(16f, 2f)]
        [TestCase(4f, -1f)]
        public void RippleWinds_AboveHdrpLimit_Throw(float canalKilometresPerHour, float pondKilometresPerHour)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterSettings().WithRippleWinds(canalKilometresPerHour, pondKilometresPerHour));
        }

        [TestCase(-1f, 300f)]
        [TestCase(150f, 0f)]
        public void RippleFade_Invalid_Throws(float startMetres, float distanceMetres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterSettings().WithRippleFade(startMetres, distanceMetres));
        }

        [Test]
        public void Tessellation_AboveHdrpLimit_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaterSettings().WithTessellation(11f));
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        public void LinearColor_ChannelOutsideZeroToOne_Throws(float channel)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LinearColor(channel, 0.5f, 0.5f));
        }
    }
}

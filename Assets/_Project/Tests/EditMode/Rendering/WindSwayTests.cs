using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class WindSwayTests
    {
        [Test]
        public void Lean_NeverExceedsTheConfiguredSway()
        {
            var sway = new WindSway(new WindSettings().WithSway(2f, 3f).WithGusts(0.5f, 10f));
            for (int i = 0; i < 500; i++)
            {
                Assert.That(Math.Abs(sway.LeanDegrees(i * 0.1f, 0.3f)), Is.LessThanOrEqualTo(2f + 0.0001f));
            }
        }

        [Test]
        public void DifferentPhases_LeanDifferently()
        {
            var sway = new WindSway(new WindSettings());

            Assert.AreNotEqual(sway.LeanDegrees(1f, 0f), sway.LeanDegrees(1f, 0.4f));
        }

        [Test]
        public void Disabled_StaysUpright()
        {
            Assert.AreEqual(0f, new WindSway(new WindSettings().Disabled()).LeanDegrees(1.3f, 0.2f));
        }

        [Test]
        public void ShippedFiles_Load()
        {
            Assert.IsTrue(WindConfig.Load().IsEnabled);
            Assert.IsFalse(GraphicsConfig.Load().IsUpscaled);
        }

        [Test]
        public void RenderScaleBelowHalf_IsInvalid()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RenderScaleSettings(30f));
        }

        [Test]
        public void MistyPreset_HasThickVolumetricFog()
        {
            var config = new LightingConfig();
            UnityEngine.JsonUtility.FromJsonOverwrite(
                "{ \"presetName\": \"mist\", \"presets\": [ { \"name\": \"mist\", \"fogMeanFreePathMetres\": 150, \"isVolumetricFogEnabled\": true, \"areCloudsEnabled\": true } ] }", config);

            SkyAtmosphere atmosphere = config.ToSettings().PresetFor(new Random(0)).Atmosphere;

            Assert.AreEqual(150f, atmosphere.FogMeanFreePathMetres);
            Assert.IsTrue(atmosphere.IsVolumetricFogEnabled && atmosphere.AreCloudsEnabled);
        }
    }
}

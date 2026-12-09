using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class GraphicsValuesTests
    {
        [Test]
        public void RenderScaleBelowHalf_IsInvalid()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new UpscalingChoice(Upscaler.Dlss, 30f));
        }

        [Test]
        public void WithoutUpscaler_RendersAtFullSize()
        {
            var upscaling = new UpscalingChoice(Upscaler.Off, 50f);

            Assert.AreEqual(100f, upscaling.EffectiveRenderScalePercent);
        }

        [Test]
        public void ToggleTwoEffectsAtOnce_Throws()
        {
            GraphicsQuality quality = GraphicsFixtures.Quality(Upscaler.Dlss, 67f, GraphicsEffects.All);

            Assert.Throws<ArgumentException>(() => quality.WithEffectToggled(GraphicsEffects.BounceLight | GraphicsEffects.Reflections));
        }

        [Test]
        public void PresetsWithUnknownDefault_Throw()
        {
            var presets = new[] { new GraphicsPreset("High", GraphicsFixtures.Quality(Upscaler.Dlss, 67f, GraphicsEffects.All)) };

            Assert.Throws<ArgumentException>(() => new GraphicsPresets(presets, "Ultra"));
        }

        [Test]
        public void PresetsWithDuplicateNames_Throw()
        {
            GraphicsQuality quality = GraphicsFixtures.Quality(Upscaler.Dlss, 67f, GraphicsEffects.All);
            var presets = new[] { new GraphicsPreset("High", quality), new GraphicsPreset("High", quality) };

            Assert.Throws<ArgumentException>(() => new GraphicsPresets(presets, "High"));
        }

        [TestCase("vsync")]
        [TestCase("unlimited")]
        [TestCase("60")]
        public void FrameRateLimitKey_RoundTrips(string key)
        {
            Assert.AreEqual(key, FrameRateLimit.FromKey(key).Key);
        }

        [TestCase("0")]
        [TestCase("fast")]
        public void InvalidFrameRateLimitKey_Throws(string key)
        {
            Assert.Throws<ArgumentException>(() => FrameRateLimit.FromKey(key));
        }

        [Test]
        public void RenderScaleBetweenSteps_IsCustomAndStepsToNextLower()
        {
            Assert.AreEqual(RenderScaleSteps.CustomName, RenderScaleSteps.NameOf(70f));
            Assert.AreEqual(67f, RenderScaleSteps.After(70f));
        }
    }
}

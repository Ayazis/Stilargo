using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Hud;
using Stilargo.Core.Rendering;
using Stilargo.Tests.EditMode.Rendering;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class GraphicsMenuTests
    {
        private FakeUpscalerSupport _upscalers;
        private GraphicsOptions _options;
        private GraphicsMenu _menu;

        [SetUp]
        public void SetUp()
        {
            _upscalers = new FakeUpscalerSupport();
            _options = new GraphicsOptions(GraphicsFixtures.Presets(), GraphicsFixtures.Capabilities(_upscalers), new FakeGraphicsChoicesStore());
            _menu = new GraphicsMenu(_options);
        }

        [Test]
        public void Sections_AreQualityEffectsAndDisplay()
        {
            CollectionAssert.AreEqual(new[] { "Quality", "Effects", "Display" }, _menu.Sections.Select(section => section.Title));
        }

        [Test]
        public void ActivatingAnEffect_TogglesItAndRelabels()
        {
            GraphicsMenuItem bounceLight = _menu.Sections[1].Items[0];
            Assert.AreEqual("Bounce light (SSGI): on", bounceLight.Label);

            bounceLight.Activate();

            Assert.AreEqual("Bounce light (SSGI): off", bounceLight.Label);
            Assert.AreEqual("Preset: Custom", _menu.PresetLabel);
        }

        [Test]
        public void ActivatingWater_StepsThroughItsQualities()
        {
            GraphicsMenuItem water = _menu.Sections[0].Items[4];
            Assert.AreEqual("Water: High (real waves)", water.Label);

            water.Activate();
            Assert.AreEqual("Water: Ultra (finest waves)", water.Label);

            water.Activate();
            Assert.AreEqual("Water: Basic", water.Label);
            Assert.AreEqual("Preset: Custom", _menu.PresetLabel);
        }

        [Test]
        public void ChangingAnotherSetting_KeepsTheWater()
        {
            _options.NextWaterQuality();

            _options.NextShadowQuality();
            _options.NextRenderScale();
            _options.ToggleEffect(GraphicsEffects.Reflections);

            Assert.AreEqual(WaterQuality.Ultra, _options.Choices.Quality.Water);
        }

        [Test]
        public void UpscalerLabel_ShowsFallbackWhenDlssIsMissing()
        {
            _upscalers.IsDlssSupported = false;

            Assert.AreEqual("Upscaler: FSR 2", _menu.UpscalerLabel);
        }

        [Test]
        public void ResolutionSlider_OnlyPendsUntilApplied()
        {
            GraphicsMenuSlider resolution = _menu.Sections[2].Sliders[0];

            resolution.SetStep(0);

            Assert.AreEqual(GraphicsFixtures.FullHd, _options.Choices.Display.Size);
            Assert.AreEqual("Resolution: 1280 × 720 (not applied yet)", resolution.Label);
            Assert.AreEqual(0, resolution.Step);
        }

        [Test]
        public void ApplyingTheResolution_ChangesTheScreenSize()
        {
            GraphicsMenuSlider resolution = _menu.Sections[2].Sliders[0];
            GraphicsMenuItem apply = _menu.Sections[2].Items[0];
            resolution.SetStep(0);

            apply.Activate();

            Assert.AreEqual(GraphicsFixtures.Hd, _options.Choices.Display.Size);
            Assert.AreEqual("Resolution: 1280 × 720", resolution.Label);
        }

        [Test]
        public void RenderScaleLabel_NamesTheStep()
        {
            Assert.AreEqual("Render scale: Quality (67 %)", _menu.RenderScaleLabel);
        }
    }
}

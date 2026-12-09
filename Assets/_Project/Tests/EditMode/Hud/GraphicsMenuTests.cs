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
        public void UpscalerLabel_ShowsFallbackWhenDlssIsMissing()
        {
            _upscalers.IsDlssSupported = false;

            Assert.AreEqual("Upscaler: FSR 2", _menu.UpscalerLabel);
        }

        [Test]
        public void RenderScaleLabel_NamesTheStep()
        {
            Assert.AreEqual("Render scale: Quality (67 %)", _menu.RenderScaleLabel);
        }
    }
}

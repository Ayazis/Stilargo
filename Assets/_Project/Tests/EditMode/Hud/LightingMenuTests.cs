using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Hud;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;
using Stilargo.Tests.EditMode.Rendering;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class LightingMenuTests
    {
        private LightingOptions _options;
        private LightingMenu _menu;

        [SetUp]
        public void SetUp()
        {
            _options = new LightingOptions(LightingConfig.Load(), new FakeLightingLookStore(), new System.Random(1));
            _menu = new LightingMenu(_options);
        }

        [Test]
        public void EverySlider_WorksAtBothEndsForEveryShippedPreset()
        {
            foreach (LightingPreset preset in _options.Presets)
            {
                _options.PickPreset(preset);
                foreach (GraphicsMenuSlider slider in _menu.CreateSections().SelectMany(section => section.Sliders))
                {
                    slider.SetStep(0);
                    Assert.AreEqual(0, slider.Step, slider.Label);
                    slider.SetStep(slider.StepCount - 1);
                    Assert.AreEqual(slider.StepCount - 1, slider.Step, slider.Label);
                }
            }
        }

        [Test]
        public void TimeSlider_ShowsTheHour()
        {
            GraphicsMenuSlider time = _menu.CreateSections()[1].Sliders[0];

            time.SetStep(74);

            Assert.AreEqual("Time of day: 18:30", time.Label);
        }

        [Test]
        public void PickedPreset_IsMarkedAndSaysWhenItWasChanged()
        {
            GraphicsMenuItem golden = _menu.CreateSections()[0].Items[0];
            Assert.AreEqual("Golden hour", golden.Label);

            golden.Activate();
            Assert.AreEqual("[Golden hour]", golden.Label);

            _options.ToggleClouds();
            Assert.AreEqual("[Golden hour, changed]", golden.Label);
        }

        [Test]
        public void Saving_AddsThePresetToTheMenu()
        {
            IReadOnlyList<GraphicsMenuSection> before = _menu.CreateSections();

            before.Last().Items[0].Activate();

            Assert.AreEqual(before[0].Items.Count + 1, _menu.CreateSections()[0].Items.Count);
        }

        [Test]
        public void ScaleByRatio_FindsItsOwnSteps()
        {
            SliderScale scale = SliderScale.ByRatio(500f, 130000f, 81);

            for (int step = 0; step < scale.StepCount; step++)
            {
                Assert.AreEqual(step, scale.StepOf(scale.ValueAt(step)));
            }
        }
    }
}

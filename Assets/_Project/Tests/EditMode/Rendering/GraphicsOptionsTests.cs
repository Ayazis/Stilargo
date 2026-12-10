using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class GraphicsOptionsTests
    {
        private FakeUpscalerSupport _upscalers;
        private FakeGraphicsChoicesStore _store;

        [SetUp]
        public void SetUp()
        {
            _upscalers = new FakeUpscalerSupport();
            _store = new FakeGraphicsChoicesStore();
        }

        private GraphicsOptions CreateOptions()
        {
            return new GraphicsOptions(GraphicsFixtures.Presets(), GraphicsFixtures.Capabilities(_upscalers), _store);
        }

        [Test]
        public void NothingSaved_StartsWithDefaultPresetAndStartingDisplay()
        {
            GraphicsOptions options = CreateOptions();

            Assert.AreEqual("High", options.Choices.PresetName);
            Assert.AreEqual(Upscaler.Dlss, options.Choices.Quality.Upscaling.Upscaler);
            Assert.AreEqual(GraphicsFixtures.Display(), options.Choices.Display);
        }

        [Test]
        public void SavedPreset_TakesQualityFromCurrentPresets()
        {
            GraphicsQuality stale = GraphicsFixtures.Quality(Upscaler.Off, 100f, GraphicsEffects.All);
            _store.Saved = new GraphicsChoices("Low", stale, GraphicsFixtures.Display());

            GraphicsOptions options = CreateOptions();

            Assert.AreEqual("Low", options.Choices.PresetName);
            Assert.AreEqual(50f, options.Choices.Quality.Upscaling.RenderScalePercent);
        }

        [Test]
        public void SavedPresetThatNoLongerExists_KeepsItsQualityAsCustom()
        {
            GraphicsQuality saved = GraphicsFixtures.Quality(Upscaler.Fsr2, 77f, GraphicsEffects.Reflections);
            _store.Saved = new GraphicsChoices("Gone", saved, GraphicsFixtures.Display());

            GraphicsOptions options = CreateOptions();

            Assert.IsTrue(options.Choices.IsCustom);
            Assert.AreEqual(77f, options.Choices.Quality.Upscaling.RenderScalePercent);
        }

        [Test]
        public void ToggleEffect_MakesChoiceCustomSavesAndRaisesChanged()
        {
            GraphicsOptions options = CreateOptions();
            int changes = 0;
            options.Changed += () => changes++;

            options.ToggleEffect(GraphicsEffects.BounceLight);

            Assert.IsTrue(options.Choices.IsCustom);
            Assert.IsFalse(options.Choices.Quality.IsOn(GraphicsEffects.BounceLight));
            Assert.AreEqual(1, changes);
            Assert.AreSame(options.Choices, _store.Saved);
        }

        [Test]
        public void NextPreset_FromCustom_GoesToFirstPreset()
        {
            GraphicsOptions options = CreateOptions();
            options.ToggleEffect(GraphicsEffects.Reflections);

            options.NextPreset();

            Assert.AreEqual("Low", options.Choices.PresetName);
        }

        [Test]
        public void NextPreset_WrapsRound()
        {
            GraphicsOptions options = CreateOptions();

            options.NextPreset();

            Assert.AreEqual("Low", options.Choices.PresetName);
        }

        [Test]
        public void DisplayChange_KeepsThePreset()
        {
            GraphicsOptions options = CreateOptions();

            options.SetScreenSizeStep(0);

            Assert.AreEqual("High", options.Choices.PresetName);
            Assert.AreEqual(GraphicsFixtures.Hd, options.Choices.Display.Size);
        }

        [Test]
        public void ScreenSizeStep_StartsAtTheLargestSize()
        {
            GraphicsOptions options = CreateOptions();

            Assert.AreEqual(2, options.ScreenSizeStepCount);
            Assert.AreEqual(1, options.ScreenSizeStep);
        }

        [Test]
        public void SetScreenSizeStep_OutOfRange_Throws()
        {
            GraphicsOptions options = CreateOptions();

            Assert.Throws<System.ArgumentOutOfRangeException>(() => options.SetScreenSizeStep(2));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => options.SetScreenSizeStep(-1));
        }

        [Test]
        public void SetScreenSizeStep_ToTheCurrentStep_DoesNotRaiseChanged()
        {
            GraphicsOptions options = CreateOptions();
            int raised = 0;
            options.Changed += () => raised++;

            options.SetScreenSizeStep(options.ScreenSizeStep);

            Assert.AreEqual(0, raised);
        }

        [Test]
        public void WithoutDlss_EffectiveUpscalerIsFsr2()
        {
            _upscalers.IsDlssSupported = false;

            GraphicsOptions options = CreateOptions();

            Assert.AreEqual(Upscaler.Fsr2, options.EffectiveUpscaler);
        }

        [Test]
        public void NextUpscaler_SkipsUnsupportedOnes()
        {
            _upscalers.IsDlssSupported = false;
            GraphicsOptions options = CreateOptions();

            options.NextUpscaler();

            Assert.AreEqual(Upscaler.Off, options.Choices.Quality.Upscaling.Upscaler);
        }

        [Test]
        public void NextUpscaler_CyclesOffFsr2Dlss()
        {
            GraphicsOptions options = CreateOptions();

            options.NextUpscaler();
            Assert.AreEqual(Upscaler.Off, options.EffectiveUpscaler);
            options.NextUpscaler();
            Assert.AreEqual(Upscaler.Fsr2, options.EffectiveUpscaler);
            options.NextUpscaler();
            Assert.AreEqual(Upscaler.Dlss, options.EffectiveUpscaler);
        }

        [Test]
        public void NextRenderScale_StepsDownAndWraps()
        {
            GraphicsOptions options = CreateOptions();

            options.NextRenderScale();
            Assert.AreEqual(58f, options.Choices.Quality.Upscaling.RenderScalePercent);
            options.NextRenderScale();
            Assert.AreEqual(50f, options.Choices.Quality.Upscaling.RenderScalePercent);
            options.NextRenderScale();
            Assert.AreEqual(100f, options.Choices.Quality.Upscaling.RenderScalePercent);
        }

        [Test]
        public void NextFrameRateLimit_StepsFromVSyncToFirstCap()
        {
            GraphicsOptions options = CreateOptions();

            options.NextFrameRateLimit();

            Assert.AreEqual(FrameRateLimit.Capped(30), options.Choices.Display.FrameRateLimit);
        }
    }
}

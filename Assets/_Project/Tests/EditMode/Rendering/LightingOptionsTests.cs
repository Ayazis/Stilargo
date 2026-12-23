using System.IO;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class LightingOptionsTests
    {
        private const float Night = 1f;

        private FakeLightingLookStore _store;
        private MatchLightingSettings _settings;
        private LightingOptions _options;

        [SetUp]
        public void SetUp()
        {
            _store = new FakeLightingLookStore();
            _settings = new MatchLightingSettings(new[] { Preset("a", 20000f), Preset("b", 50000f) }, "a");
            _options = Create();
        }

        [Test]
        public void Start_IsTheConfiguredPresetUntouched()
        {
            Assert.AreSame(_settings.Presets[0], _options.Current);
            Assert.IsFalse(_options.IsTuned);
        }

        [Test]
        public void SetValue_ChangesOnlyThatValueAndReportsIt()
        {
            int changes = 0;
            _options.Changed += () => changes++;

            _options.SetValue(LightingDial.FillBrightness, 0f);

            Assert.IsFalse(_options.Current.Fill.IsOn);
            Assert.AreEqual(20000f, _options.Current.Sun.IlluminanceLux);
            Assert.IsTrue(_options.IsTuned);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void GoldenTint_LeavesTheSharedDefaultGradeAlone()
        {
            _options.SetValue(LightingDial.GoldenTint, 0f);

            Assert.AreEqual(0f, _options.Current.Grade.GoldenTintPercent);
            Assert.AreEqual(ColorGrade.DefaultGoldenTintPercent, ColorGrade.Default.GoldenTintPercent);
        }

        [Test]
        public void PickPreset_DropsTuningAndTime()
        {
            _options.SetValue(LightingDial.Saturation, -50f);
            _options.SetHour(Night);

            _options.PickPreset(_settings.Presets[1]);

            Assert.AreSame(_settings.Presets[1], _options.Current);
            Assert.IsNull(_options.Hour);
        }

        [Test]
        public void ReturningFromNightToMidday_RestoresTheDaytimeBrightness()
        {
            _options.SetHour(Night);
            _options.SetHour(13f);

            Assert.AreEqual(20000f, _options.Current.Sun.IlluminanceLux, 0.1f);
            Assert.AreEqual(3000f, _options.Current.Fill.IlluminanceLux, 0.1f);
        }

        [Test]
        public void MovingTheSunByHand_ReleasesTheTimeOfDay()
        {
            _options.SetHour(8f);

            _options.SetValue(LightingDial.SunHeight, 70f);

            Assert.IsNull(_options.Hour);
            Assert.AreEqual(70f, _options.Current.Sun.PitchDegrees);
        }

        [Test]
        public void SavedLook_StartsTheNextMatchAndJoinsThePresets()
        {
            _options.SetHour(Night);
            _options.SaveLook();

            LightingOptions next = Create();

            Assert.AreEqual(LightingOptions.SavedLookName, next.PresetName);
            Assert.AreEqual(TimeOfDaySettings.DefaultMoonIlluminanceLux, next.Current.Sun.IlluminanceLux);
            Assert.AreEqual(3, next.Presets.Count);
        }

        [Test]
        public void ForgettingTheSavedLook_StartsFromTheConfigAgain()
        {
            _options.SaveLook();
            _options.ForgetSavedLook();

            Assert.AreEqual("a", Create().PresetName);
            Assert.AreEqual(2, _options.Presets.Count);
        }

        [Test]
        public void LookFile_RoundTripsEveryValue()
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            var file = new LightingLookFile(path);
            LightingPreset look = new LightingPreset("look", new SunLight(33f, 44f, 5500f, 7000f).WithShadowSoftness(6f), new FillLight(800f, 7100f), -0.5f)
                .WithAtmosphere(new SkyAtmosphere(250f).WithClouds().WithOvercastSky(9000f))
                .WithGrade(new ColorGrade(-20f, 8f, 10f).WithGoldenTint(30f));
            try
            {
                file.Save(look);
                Assert.IsTrue(file.TryLoad(out LightingPreset loaded));

                Assert.AreEqual(33f, loaded.Sun.PitchDegrees);
                Assert.AreEqual(44f, loaded.Sun.YawDegrees);
                Assert.AreEqual(5500f, loaded.Sun.TemperatureKelvin);
                Assert.AreEqual(7000f, loaded.Sun.IlluminanceLux);
                Assert.AreEqual(6f, loaded.Sun.ShadowSoftness);
                Assert.AreEqual(800f, loaded.Fill.IlluminanceLux);
                Assert.AreEqual(7100f, loaded.Fill.TemperatureKelvin);
                Assert.AreEqual(-0.5f, loaded.ExposureCompensationEv);
                Assert.AreEqual(250f, loaded.Atmosphere.FogMeanFreePathMetres);
                Assert.IsTrue(loaded.Atmosphere.AreCloudsEnabled);
                Assert.AreEqual(9000f, loaded.Atmosphere.OvercastSkyLux);
                Assert.IsFalse(loaded.Atmosphere.IsVolumetricFogEnabled);
                Assert.AreEqual(-20f, loaded.Grade.SaturationPercent);
                Assert.AreEqual(8f, loaded.Grade.ContrastPercent);
                Assert.AreEqual(10f, loaded.Grade.WarmthPercent);
                Assert.AreEqual(30f, loaded.Grade.GoldenTintPercent);
            }
            finally
            {
                file.Forget();
            }

            Assert.IsFalse(file.TryLoad(out _));
        }

        private static LightingPreset Preset(string name, float lux)
        {
            return new LightingPreset(name, new SunLight(50f, 40f, 6500f, lux), new FillLight(3000f, 7000f), 0f);
        }

        private LightingOptions Create()
        {
            return new LightingOptions(_settings, _store, new System.Random(1));
        }
    }
}

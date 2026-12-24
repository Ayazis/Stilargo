using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class EveningLightTests
    {
        private static LightingPreset Dusk()
        {
            return Day("dusk").WithEvening(new EveningLight(12f, 12500f, 0.8f)
                .WithHaze(new EveningHaze(new LinearColor(0.1f, 0.2f, 0.3f), 26000f))
                .WithLamps(new LampLight(600000f, 13f, 2600f), new LampLight(100000f, 9f, 3400f))
                .WithDarkHouse(
                    new FlashlightLight(new SpotBeam(new LampLight(5000f, 11f, 3100f), 40f, 0.5f), 12f, 700f)
                        .WithFindGlow(new LampLight(500f, 2f, 5100f))
                        .WithSoldierGlow(new LampLight(300f, 4f, 4100f)),
                    new HouseDarkness(0.2f, 0.7f))
                .WithGlow(60000f, 9000f)
                .WithFinish(new EveningFinish(0.4f, 2.5f, 0.25f)));
        }

        private static LightingPreset Day(string name)
        {
            return new LightingPreset(name, new SunLight(22f, 305f, 11000f, 4600f), FillLight.Off, 0f);
        }

        [Test]
        public void Preset_IsDaylightUnlessItHasAnEvening()
        {
            Assert.IsFalse(Day("day").IsEvening);
            Assert.IsTrue(Dusk().IsEvening);
        }

        [Test]
        public void TuningADial_KeepsTheEvening()
        {
            var options = new LightingOptions(new MatchLightingSettings(new[] { Dusk() }, "dusk"), new FakeLightingLookStore(), new Random(1));

            options.SetValue(LightingDial.Contrast, 30f);

            Assert.AreEqual(600000f, options.Current.Evening.Lamps.Candela);
        }

        [Test]
        public void PickingADaylightPreset_EndsTheEvening()
        {
            var settings = new MatchLightingSettings(new[] { Dusk(), Day("day") }, "dusk");
            var options = new LightingOptions(settings, new FakeLightingLookStore(), new Random(1));

            options.PickPreset(settings.Presets[1]);

            Assert.IsFalse(options.Current.IsEvening);
        }

        [Test]
        public void Entry_RoundTripsEveryValue()
        {
            EveningLight evening = LightingPresetEntry.From(Dusk()).ToPreset().Evening;

            Assert.AreEqual(12f, evening.ExposureEv);
            Assert.AreEqual(12500f, evening.SkyNits);
            Assert.AreEqual(0.8f, evening.AmbientShare);
            Assert.AreEqual(new LinearColor(0.1f, 0.2f, 0.3f), evening.Haze.Color);
            Assert.AreEqual(26000f, evening.Haze.Nits);
            Assert.AreEqual((600000f, 13f, 2600f), (evening.Lamps.Candela, evening.Lamps.RangeMetres, evening.Lamps.TemperatureKelvin));
            Assert.AreEqual((100000f, 9f, 3400f), (evening.Lantern.Candela, evening.Lantern.RangeMetres, evening.Lantern.TemperatureKelvin));
            FlashlightLight flashlight = evening.Flashlight;
            LampLight lamp = flashlight.Beam.Lamp;
            LampLight glow = flashlight.SoldierGlow;
            Assert.AreEqual((5000f, 11f, 3100f), (lamp.Candela, lamp.RangeMetres, lamp.TemperatureKelvin));
            Assert.AreEqual((40f, 0.5f), (flashlight.Beam.ConeDegrees, flashlight.Beam.InnerConeShare));
            Assert.AreEqual((12f, 700f), (flashlight.TiltDownDegrees, flashlight.LensNits));
            Assert.AreEqual((300f, 4f, 4100f), (glow.Candela, glow.RangeMetres, glow.TemperatureKelvin));
            LampLight find = flashlight.FindGlow;
            Assert.AreEqual((500f, 2f, 5100f), (find.Candela, find.RangeMetres, find.TemperatureKelvin));
            Assert.AreEqual((0.2f, 0.7f), (evening.Darkness.AmbientShare, evening.Darkness.WindowLightShare));
            Assert.AreEqual((60000f, 9000f), (evening.BulbNits, evening.WindowNits));
            Assert.AreEqual((0.4f, 2.5f, 0.25f), (evening.Finish.Bloom, evening.Finish.ContactShade, evening.Finish.Vignette));
        }

        [Test]
        public void Entry_OfADaylightPreset_StaysDaylight()
        {
            Assert.IsNull(LightingPresetEntry.From(Day("day")).ToPreset().Evening);
        }

        [Test]
        public void ShippedFile_StartsInTheBlueHourWithItsLampsLit()
        {
            MatchLightingSettings settings = LightingConfig.Load();
            LightingPreset start = settings.Presets.Single(preset => preset.Name == settings.PresetName);

            Assert.AreEqual("blueHour", start.Name);
            Assert.IsTrue(start.Evening.Lamps.IsOn);
            Assert.IsTrue(start.Evening.Flashlight.Beam.Lamp.IsOn);
        }

        [TestCase(-10f, 1f, 1f)]
        [TestCase(12f, -1f, 1f)]
        [TestCase(12f, 1f, float.NaN)]
        public void Values_OutOfRange_Throw(float exposureEv, float skyNits, float ambientShare)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new EveningLight(exposureEv, skyNits, ambientShare));
        }
    }
}

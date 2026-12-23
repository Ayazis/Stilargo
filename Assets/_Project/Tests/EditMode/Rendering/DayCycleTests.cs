using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class DayCycleTests
    {
        private const float Midday = 13f;
        private const float Midnight = 1f;
        private const float Tolerance = 0.01f;

        private readonly DayCycle _cycle = new DayCycle(TimeOfDaySettings.Default);
        private readonly SunLight _daytime = new SunLight(50f, 40f, 6500f, 20000f).WithShadowSoftness(4f);

        [Test]
        public void Midday_KeepsTheDaytimeBrightnessAndColourAtTheHighestPoint()
        {
            SunLight sun = _cycle.SunAt(Midday, _daytime);

            Assert.AreEqual(TimeOfDaySettings.DefaultNoonHeightDegrees, sun.PitchDegrees, Tolerance);
            Assert.AreEqual(20000f, sun.IlluminanceLux, Tolerance);
            Assert.AreEqual(6500f, sun.TemperatureKelvin, Tolerance);
            Assert.AreEqual(4f, sun.ShadowSoftness);
        }

        [Test]
        public void Morning_ShinesWestAndEvening_ShinesEast()
        {
            Assert.AreEqual(270f, _cycle.SunAt(TimeOfDaySettings.DefaultSunriseHour, _daytime).YawDegrees, Tolerance);
            Assert.That(_cycle.SunAt(19.5f, _daytime).YawDegrees, Is.InRange(75f, 90f));
        }

        [Test]
        public void LowSun_IsWarmerAndDimmer()
        {
            SunLight evening = _cycle.SunAt(19f, _daytime);

            Assert.Less(evening.TemperatureKelvin, 6500f);
            Assert.Less(evening.IlluminanceLux, 20000f);
        }

        [Test]
        public void Night_IsMoonlightWithoutFill()
        {
            SunLight moon = _cycle.SunAt(Midnight, _daytime);

            Assert.AreEqual(TimeOfDaySettings.DefaultMoonIlluminanceLux, moon.IlluminanceLux);
            Assert.AreEqual(TimeOfDaySettings.DefaultMoonHeightDegrees, moon.PitchDegrees, Tolerance);
            Assert.IsFalse(_cycle.FillAt(Midnight, new FillLight(9000f, 7000f)).IsOn);
        }

        [Test]
        public void OvercastSky_DimsAtNightButStaysLit()
        {
            Assert.AreEqual(12000f, _cycle.OvercastSkyLuxAt(Midday, 12000f), 1f);
            Assert.AreEqual(12000f * TimeOfDaySettings.DefaultNightSkyShare, _cycle.OvercastSkyLuxAt(Midnight, 12000f), 1f);
            Assert.AreEqual(0f, _cycle.OvercastSkyLuxAt(Midday, 0f));
        }

        [Test]
        public void EveryQuarterHour_GivesAValidLight()
        {
            for (float hour = 0f; hour < TimeOfDaySettings.HoursPerDay; hour += 0.25f)
            {
                float asked = hour;
                Assert.DoesNotThrow(() => _cycle.SunAt(asked, _daytime));
            }
        }

        [Test]
        public void HourOutsideTheDay_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _cycle.SunAt(24f, _daytime));
            Assert.Throws<ArgumentOutOfRangeException>(() => _cycle.SunAt(-1f, _daytime));
        }

        [Test]
        public void SunsetBeforeSunrise_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TimeOfDaySettings(20f, 6f));
        }
    }
}

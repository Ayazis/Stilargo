using System;
using NUnit.Framework;
using Stilargo.Core.Performance;

namespace Stilargo.Tests.EditMode.Performance
{
    public sealed class FrameRateMeterTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void AddFrame_BeforeTheIntervalEnds_ReportsNothing()
        {
            var meter = new FrameRateMeter(new PerformanceSettings(true, 0.5f));

            Assert.That(meter.AddFrame(0.2f), Is.False);
            Assert.That(meter.Latest.FramesPerSecond, Is.Zero);
        }

        [Test]
        public void AddFrame_CompletingTheInterval_ReportsRateAverageAndWorst()
        {
            var meter = new FrameRateMeter(new PerformanceSettings(true, 0.5f));
            meter.AddFrame(0.125f);
            meter.AddFrame(0.25f);

            Assert.That(meter.AddFrame(0.125f), Is.True);
            Assert.That(meter.Latest.FramesPerSecond, Is.EqualTo(6f).Within(Tolerance));
            Assert.That(meter.Latest.AverageFrameMilliseconds, Is.EqualTo(500f / 3f).Within(Tolerance));
            Assert.That(meter.Latest.WorstFrameMilliseconds, Is.EqualTo(250f).Within(Tolerance));
        }

        [Test]
        public void AddFrame_AfterAnInterval_StartsMeasuringAfresh()
        {
            var meter = new FrameRateMeter(new PerformanceSettings(true, 0.5f));
            meter.AddFrame(0.5f);
            meter.AddFrame(0.25f);
            meter.AddFrame(0.25f);

            Assert.That(meter.Latest.FramesPerSecond, Is.EqualTo(4f).Within(Tolerance));
            Assert.That(meter.Latest.WorstFrameMilliseconds, Is.EqualTo(250f).Within(Tolerance));
        }

        [Test]
        public void AddFrame_WithNoDuration_IsIgnored()
        {
            var meter = new FrameRateMeter(new PerformanceSettings(true, 0.5f));
            meter.AddFrame(0f);
            meter.AddFrame(0.5f);

            Assert.That(meter.Latest.FramesPerSecond, Is.EqualTo(2f).Within(Tolerance));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void Settings_WithAnIntervalNotAboveZero_AreRejected(float interval)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PerformanceSettings(true, interval));
        }
    }
}

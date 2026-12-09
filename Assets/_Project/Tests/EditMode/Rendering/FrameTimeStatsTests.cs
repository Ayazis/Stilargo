using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class FrameTimeStatsTests
    {
        [Test]
        public void MeanMilliseconds_AveragesTheFrames()
        {
            var stats = new FrameTimeStats();
            stats.Add(0.01f);
            stats.Add(0.02f);

            Assert.AreEqual(15f, stats.MeanMilliseconds, 1e-4f);
        }

        [Test]
        public void PercentileMilliseconds_IsTheFrameThatShareStayedWithin()
        {
            var stats = new FrameTimeStats();
            for (int frame = 1; frame <= 20; frame++)
            {
                stats.Add(frame / 1000f);
            }

            Assert.AreEqual(19f, stats.PercentileMilliseconds(0.95f), 1e-4f);
            Assert.AreEqual(20f, stats.PercentileMilliseconds(1f), 1e-4f);
            Assert.AreEqual(1f, stats.PercentileMilliseconds(0.01f), 1e-4f);
        }

        [Test]
        public void Summaries_NeedFrames()
        {
            var stats = new FrameTimeStats();

            Assert.Throws<InvalidOperationException>(() => _ = stats.MeanMilliseconds);
            Assert.Throws<InvalidOperationException>(() => stats.PercentileMilliseconds(0.95f));
        }

        [TestCase(0f)]
        [TestCase(-0.01f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Add_RejectsImpossibleFrameTimes(float seconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FrameTimeStats().Add(seconds));
        }

        [TestCase(0f)]
        [TestCase(1.5f)]
        public void PercentileMilliseconds_RejectsSharesOutsideZeroToOne(float share)
        {
            var stats = new FrameTimeStats();
            stats.Add(0.01f);

            Assert.Throws<ArgumentOutOfRangeException>(() => stats.PercentileMilliseconds(share));
        }
    }
}

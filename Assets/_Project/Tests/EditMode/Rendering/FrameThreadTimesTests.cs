using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class FrameThreadTimesTests
    {
        [Test]
        public void Means_AverageEachThreadOverTheFrames()
        {
            var times = new FrameThreadTimes();
            times.Add(40d, 10d, 20d);
            times.Add(60d, 30d, 40d);

            Assert.AreEqual(2, times.Count);
            Assert.AreEqual(50d, times.MainThreadMilliseconds, 1e-9);
            Assert.AreEqual(20d, times.RenderThreadMilliseconds, 1e-9);
            Assert.AreEqual(30d, times.PresentWaitMilliseconds, 1e-9);
            Assert.AreEqual(0.6d, times.PresentWaitShare, 1e-9);
        }

        [Test]
        public void ZeroWait_IsAllowed()
        {
            var times = new FrameThreadTimes();
            times.Add(16d, 0d, 0d);

            Assert.AreEqual(0d, times.PresentWaitShare);
        }

        [Test]
        public void NoFrames_HasNoMean()
        {
            Assert.Throws<InvalidOperationException>(() => _ = new FrameThreadTimes().MainThreadMilliseconds);
        }

        [TestCase(0d, 1d, 1d)]
        [TestCase(10d, -1d, 1d)]
        [TestCase(10d, 1d, -1d)]
        [TestCase(double.PositiveInfinity, 1d, 1d)]
        public void InvalidTimes_AreRejected(double main, double render, double wait)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FrameThreadTimes().Add(main, render, wait));
        }
    }
}

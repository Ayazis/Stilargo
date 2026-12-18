using NUnit.Framework;
using Stilargo.Core.Capture;

namespace Stilargo.Tests.EditMode.Capture
{
    public sealed class PartMotionTests
    {
        [TestCase(0f, 0f)]
        [TestCase(0.5f, 0f)]
        [TestCase(1f, 0.5f)]
        [TestCase(1.5f, 1f)]
        [TestCase(9f, 1f)]
        public void WaitsOutTheDelayThenEasesToOpen(float elapsed, float expected)
        {
            Assert.AreEqual(expected, PartMotion.Progress(elapsed, 0.5f, 1f), 0.001f);
        }
    }
}

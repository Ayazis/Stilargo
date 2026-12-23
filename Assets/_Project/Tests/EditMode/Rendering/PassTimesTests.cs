using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class PassTimesTests
    {
        [Test]
        public void Means_AverageEachPassOverAllFrames_SlowestFirst()
        {
            var times = new PassTimes();
            times.AddFrame(Frame(("Shadows", 2d), ("Fog", 5d)));
            times.AddFrame(Frame(("Shadows", 4d)));

            IReadOnlyList<KeyValuePair<string, double>> means = times.MeansFrom(0d);

            CollectionAssert.AreEqual(new[] { "Shadows", "Fog" }, means.Select(pass => pass.Key));
            CollectionAssert.AreEqual(new[] { 3d, 2.5d }, means.Select(pass => pass.Value));
        }

        [Test]
        public void MeansFrom_LeavesOutQuickPasses()
        {
            var times = new PassTimes();
            times.AddFrame(Frame(("Slow", 1d), ("Quick", 0.01d)));

            Assert.AreEqual("Slow", times.MeansFrom(0.1d).Single().Key);
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        public void InvalidTime_IsRejected(double milliseconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PassTimes().AddFrame(Frame(("Pass", milliseconds))));
        }

        private static IEnumerable<KeyValuePair<string, double>> Frame(params (string Name, double Milliseconds)[] passes)
        {
            return passes.Select(pass => new KeyValuePair<string, double>(pass.Name, pass.Milliseconds));
        }
    }
}

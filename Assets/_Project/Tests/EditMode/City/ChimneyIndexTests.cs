using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.City;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class ChimneyIndexTests
    {
        [Test]
        public void TryTopAt_FindsTheChimneyOfTheBuildingOnThatPlot()
        {
            var index = new ChimneyIndex();
            index.Add(new Vector3(10f, 0f, 10f), new[] { new Vector3(12f, 13f, 9f) });
            index.Add(new Vector3(30f, 0f, 10f), new[] { new Vector3(31f, 11f, 11f) });

            bool found = index.TryTopAt(30f, 10f, out Vector3 top);

            Assert.That(found, Is.True);
            Assert.That(top, Is.EqualTo(new Vector3(31f, 11f, 11f)));
        }

        [Test]
        public void TryTopAt_IsFalseForABuildingWithoutChimneys()
        {
            var index = new ChimneyIndex();
            index.Add(new Vector3(10f, 0f, 10f), new Vector3[0]);

            Assert.That(index.TryTopAt(10f, 10f, out _), Is.False);
        }
    }
}

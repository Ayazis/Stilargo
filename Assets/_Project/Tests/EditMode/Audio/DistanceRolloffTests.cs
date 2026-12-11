using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Audio;

namespace Stilargo.Tests.EditMode.Audio
{
    public sealed class DistanceRolloffTests
    {
        private const float Tolerance = 0.0001f;

        private static DistanceRolloff CreateRolloff()
        {
            return new DistanceRolloff(new AudioSettings().WithFalloff(20f, 400f).WithDistantBlend(70f, 160f));
        }

        [Test]
        public void SingleLayer_IsFullWithinTheFullVolumeDistance()
        {
            Assert.AreEqual(1f, CreateRolloff().SingleLayerGain(10f), Tolerance);
        }

        [Test]
        public void SingleLayer_FallsWithTheInverseOfDistance()
        {
            Assert.AreEqual(0.5f, CreateRolloff().SingleLayerGain(40f), Tolerance);
        }

        [Test]
        public void SingleLayer_IsSilentAtTheSilentDistance()
        {
            Assert.AreEqual(0f, CreateRolloff().SingleLayerGain(400f), Tolerance);
        }

        [Test]
        public void SingleLayer_IsNotFadedUpToHalfTheSilentDistance()
        {
            Assert.AreEqual(0.1f, CreateRolloff().SingleLayerGain(200f), Tolerance);
        }

        [Test]
        public void SingleLayer_FadesTowardsSilenceOverTheOuterHalf()
        {
            float inverseDistance = 20f / 300f;
            float halfWayThroughTheFade = 0.5f;

            Assert.AreEqual(inverseDistance * halfWayThroughTheFade, CreateRolloff().SingleLayerGain(300f), Tolerance);
        }

        [Test]
        public void CloseLayerOnly_IsHeardNearby()
        {
            DistanceRolloff rolloff = CreateRolloff();

            Assert.AreEqual(rolloff.SingleLayerGain(50f), rolloff.CloseLayerGain(50f), Tolerance);
            Assert.AreEqual(0f, rolloff.DistantLayerGain(50f), Tolerance);
        }

        [Test]
        public void DistantLayerOnly_IsHeardFarAway()
        {
            DistanceRolloff rolloff = CreateRolloff();

            Assert.AreEqual(0f, rolloff.CloseLayerGain(200f), Tolerance);
            Assert.AreEqual(rolloff.SingleLayerGain(200f), rolloff.DistantLayerGain(200f), Tolerance);
        }

        [TestCase(80f)]
        [TestCase(115f)]
        [TestCase(150f)]
        public void Layers_AddUpToTheSingleLayerInTheBlend(float distance)
        {
            DistanceRolloff rolloff = CreateRolloff();

            Assert.AreEqual(rolloff.SingleLayerGain(distance), rolloff.CloseLayerGain(distance) + rolloff.DistantLayerGain(distance), Tolerance);
        }

        [Test]
        public void Sample_CoversZeroToTheSilentDistanceInOrder()
        {
            DistanceRolloff rolloff = CreateRolloff();

            var points = rolloff.Sample(rolloff.SingleLayerGain);

            Assert.AreEqual(0f, points.First().X, Tolerance);
            Assert.AreEqual(1f, points.Last().X, Tolerance);
            CollectionAssert.IsOrdered(points.Select(point => point.X));
        }
    }
}

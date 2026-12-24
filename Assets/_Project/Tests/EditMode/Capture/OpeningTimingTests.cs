using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Capture
{
    public sealed class OpeningTimingTests
    {
        private const float Tolerance = 0.0001f;

        private OpeningTiming _timing;

        [SetUp]
        public void SetUp()
        {
            _timing = new OpeningTiming(new StartHouseSettings()
                .WithOpenSeconds(0.5f, 0.9f)
                .WithLootTiming(2f, 0.4f)
                .WithHandReach(0.3f));
        }

        [TestCase(OpeningKind.Drawer, 0.3f, 0.8f)]
        [TestCase(OpeningKind.Cupboard, 0.3f, 1.2f)]
        [TestCase(OpeningKind.KeyUnlock, 0.7f, 1.6f)]
        [TestCase(OpeningKind.Forced, 0.7f, 1.6f)]
        public void FindsAreRevealedOnlyOnceThePartsAreOpen(OpeningKind opening, float partsStart, float reveal)
        {
            Assert.AreEqual(partsStart, _timing.PartsStartSeconds(opening), Tolerance);
            Assert.AreEqual(reveal, _timing.RevealSeconds(opening), Tolerance);
        }

        [Test]
        public void APackIsRevealedAsSoonAsTheHandArrives()
        {
            Assert.AreEqual(0.3f, _timing.RevealSeconds(OpeningKind.Pack), Tolerance);
        }
    }
}

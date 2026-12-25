using NUnit.Framework;
using Stilargo.Core.Animation;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class ProneSequenceTests
    {
        private const float GetDownSeconds = 1f;
        private const float GetUpSeconds = 2f;
        private const float Tolerance = 0.001f;

        private static readonly ProneInput LyingStill = new ProneInput(true, false, true);
        private static readonly ProneInput RisingStill = new ProneInput(false, false, true);

        private static ProneSequence CreateSequence()
        {
            return new ProneSequence(GetDownSeconds, GetUpSeconds);
        }

        [Test]
        public void StandingSoldierHasNoProneState()
        {
            ProneSequence sequence = CreateSequence();

            Assert.IsNull(sequence.Advance(RisingStill, 0.1f));
            Assert.IsFalse(sequence.IsLying);
        }

        [Test]
        public void StillSoldierGetsDownBeforeLying()
        {
            ProneSequence sequence = CreateSequence();

            Assert.AreEqual(ProneSequence.GetDown, sequence.Advance(LyingStill, 0.25f));
            Assert.AreEqual(0.25f, sequence.Progress, Tolerance);
            Assert.AreEqual(ProneSequence.Idle, sequence.Advance(LyingStill, GetDownSeconds));
        }

        [Test]
        public void LyingSoldierGetsUpBeforeStanding()
        {
            ProneSequence sequence = CreateSequence();
            sequence.Advance(LyingStill, GetDownSeconds);

            Assert.AreEqual(ProneSequence.GetUp, sequence.Advance(RisingStill, 0.5f));
            Assert.AreEqual(0.25f, sequence.Progress, Tolerance);
            Assert.IsTrue(sequence.IsLying);
            Assert.IsNull(sequence.Advance(RisingStill, GetUpSeconds));
            Assert.IsFalse(sequence.IsLying);
        }

        [Test]
        public void TurningBackHalfwayContinuesFromThere()
        {
            ProneSequence sequence = CreateSequence();
            sequence.Advance(LyingStill, 0.5f);

            Assert.AreEqual(ProneSequence.GetUp, sequence.Advance(RisingStill, 0f));
            Assert.AreEqual(0.5f, sequence.Progress, Tolerance);
        }

        [TestCase(true, ProneSequence.Crawl)]
        [TestCase(false, ProneSequence.UnarmedCrawl)]
        public void MovingSoldierCrawlsStraightAway(bool isArmed, string state)
        {
            ProneSequence sequence = CreateSequence();

            Assert.AreEqual(state, sequence.Advance(new ProneInput(true, true, isArmed), 0.01f));
        }

        [Test]
        public void SoldierOrderedUpOnTheMoveStandsStraightAway()
        {
            ProneSequence sequence = CreateSequence();
            sequence.Advance(LyingStill, GetDownSeconds);

            Assert.IsNull(sequence.Advance(new ProneInput(false, true, true), 0.01f));
        }

        [Test]
        public void StillSoldierWithoutAGunLiesUnarmed()
        {
            ProneSequence sequence = CreateSequence();

            Assert.AreEqual(ProneSequence.UnarmedIdle, sequence.Advance(new ProneInput(true, false, false), GetDownSeconds));
        }
    }
}

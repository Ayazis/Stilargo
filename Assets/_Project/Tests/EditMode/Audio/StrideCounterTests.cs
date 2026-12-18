using System;
using NUnit.Framework;
using Stilargo.Core.Audio;

namespace Stilargo.Tests.EditMode.Audio
{
    public sealed class StrideCounterTests
    {
        [Test]
        public void Walk_StepsOnceAStrideIsCovered()
        {
            var stride = new StrideCounter(1f);

            Assert.IsFalse(stride.Walk(0.6f));
            Assert.IsTrue(stride.Walk(0.6f));
            Assert.IsFalse(stride.Walk(0.6f));
        }

        [Test]
        public void Walk_IgnoresATeleport()
        {
            var stride = new StrideCounter(1f);

            Assert.IsFalse(stride.Walk(25f));
            Assert.IsFalse(stride.Walk(0.5f));
        }

        [Test]
        public void Constructor_RejectsAZeroStride()
        {
            Assert.That(() => new StrideCounter(0f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void SecondsRange_PicksBetweenItsEnds()
        {
            Assert.AreEqual(4f, new SecondsRange(2f, 6f).At(0.5f), 0.0001f);
        }

        [Test]
        public void SecondsRange_RejectsAMaximumBelowTheMinimum()
        {
            Assert.That(() => new SecondsRange(5f, 1f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void CueRecording_RejectsANegativeAudibleRange()
        {
            var recording = new CueRecording(SoundCue.FootstepOutdoor, 1f, new[] { "a.ogg" }, null);

            Assert.That(() => recording.WithAudibleRange(-1f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}

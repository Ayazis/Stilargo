using System;
using NUnit.Framework;
using Stilargo.Core.Sound;

namespace Stilargo.Tests.EditMode.Sound
{
    public sealed class LoudnessTrackTests
    {
        private const int Rate = 12000;

        [Test]
        public void ALongSoundIsLoudForAsLongAsItIsHeard()
        {
            LoudnessTrack track = LoudnessTrack.Measure(Recording(1f, 3f, 5f), Rate);

            Assert.AreEqual(3f, track.Seconds, LoudnessTrack.StepSeconds);
            Assert.AreEqual(1f, track.Steps[0], 0.01f);
            Assert.AreEqual(1f, track.Steps[30], 0.01f);
            Assert.AreEqual(0f, track.Steps[40], 0.01f);
        }

        [Test]
        public void ASilentRecordingHasNoLength()
        {
            Assert.AreEqual(0f, LoudnessTrack.Measure(new float[Rate], Rate).Seconds);
        }

        [Test]
        public void AQuietRecordingIsDrawnAsStronglyAsALoudOne()
        {
            LoudnessTrack track = LoudnessTrack.Measure(Recording(0.01f, 1f, 1f), Rate);

            Assert.AreEqual(1f, track.Steps[0], 0.01f);
        }

        [Test]
        public void MixingAddsALaterSound()
        {
            var track = new LoudnessTrack();
            track.Mix(LoudnessTrack.Measure(Recording(1f, 0.5f, 0.5f), Rate), 0f);
            track.Mix(LoudnessTrack.Measure(Recording(1f, 1f, 1f), Rate), 1f);

            Assert.AreEqual(2f, track.Seconds, 0.01f);
            Assert.AreEqual(0f, track.Steps[9]);
            Assert.AreEqual(1f, track.Steps[12], 0.01f);
            Assert.DoesNotThrow(() => track.Mix(LoudnessTrack.Pulse(), 100f));
        }

        [Test]
        public void ClearingStartsAfresh()
        {
            LoudnessTrack track = LoudnessTrack.Pulse();
            track.Clear();

            Assert.AreEqual(0f, track.Seconds);
            Assert.AreEqual(0f, track.Steps[0]);
        }

        private static float[] Recording(float level, float loudSeconds, float seconds)
        {
            var samples = new float[(int)(seconds * Rate)];
            Array.Fill(samples, level, 0, (int)(loudSeconds * Rate));
            return samples;
        }
    }
}

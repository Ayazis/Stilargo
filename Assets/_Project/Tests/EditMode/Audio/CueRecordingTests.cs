using System;
using NUnit.Framework;
using Stilargo.Core.Audio;

namespace Stilargo.Tests.EditMode.Audio
{
    public sealed class CueRecordingTests
    {
        [Test]
        public void Constructor_KeepsTheTakes()
        {
            var recording = new CueRecording(SoundCue.RifleShot, 0.9f, new[] { "Guns/a.ogg", "Guns/b.wav" }, new[] { "Guns/far.ogg" });

            Assert.AreEqual(2, recording.CloseFiles.Count);
            Assert.AreEqual(1, recording.DistantFiles.Count);
        }

        [Test]
        public void Constructor_RejectsNoCloseTakes()
        {
            Assert.That(() => new CueRecording(SoundCue.RifleShot, 1f, new string[0], null), Throws.ArgumentException);
        }

        [TestCase("Guns/a.mp3")]
        [TestCase("../outside.ogg")]
        [TestCase("")]
        public void Constructor_RejectsBadFileNames(string file)
        {
            Assert.That(() => new CueRecording(SoundCue.RifleShot, 1f, new[] { file }, null), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void Constructor_RejectsVolumeAboveOne()
        {
            Assert.That(() => new CueRecording(SoundCue.RifleShot, 1.5f, new[] { "a.ogg" }, null), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void WithRecordings_RejectsTheSameCueTwice()
        {
            var recording = new CueRecording(SoundCue.Death, 1f, new[] { "a.ogg" }, null);

            Assert.That(() => new AudioSettings().WithRecordings(new[] { recording, recording }), Throws.ArgumentException);
        }

        [Test]
        public void WithDistantBlend_RejectsAnEndBeyondTheSilentDistance()
        {
            Assert.That(() => new AudioSettings().WithFalloff(20f, 100f).WithDistantBlend(50f, 150f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}

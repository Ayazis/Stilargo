using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class PhotoTourSettingsTests
    {
        private static PhotoPose Pose(string name)
        {
            return new PhotoPose(name, 0f, 0f, 30f, 60f, 0f);
        }

        [Test]
        public void Off_IsNotRequested()
        {
            Assert.IsFalse(PhotoTourSettings.Off.IsRequested);
            Assert.AreEqual(0, PhotoTourSettings.Off.Shots.Count);
        }

        [Test]
        public void WithFolderAndPoses_IsRequested()
        {
            var settings = new PhotoTourSettings("Shots", 5f, 1f, new[] { Pose("a"), Pose("b") });

            Assert.IsTrue(settings.IsRequested);
            Assert.AreEqual(2, settings.Shots.Count);
        }

        [Test]
        public void WithFogLifted_KeepsTheTourAndLiftsTheFog()
        {
            PhotoTourSettings settings = new PhotoTourSettings("Shots", 5f, 1f, new[] { Pose("a") }).WithFogLifted(true);

            Assert.IsTrue(settings.IsFogLifted);
            Assert.AreEqual("Shots", settings.OutputFolder);
            Assert.AreEqual(1, settings.Shots.Count);
        }

        [Test]
        public void WithLightingPreset_KeepsFogAndNamesThePreset()
        {
            PhotoTourSettings settings = new PhotoTourSettings("Shots", 5f, 1f, new[] { Pose("a") })
                .WithFogLifted(true)
                .WithLightingPreset("goldenHour");

            Assert.AreEqual("goldenHour", settings.LightingPresetName);
            Assert.IsTrue(settings.IsFogLifted);
        }

        [Test]
        public void WithEmptyLightingPreset_KeepsTheMatchChoice()
        {
            PhotoTourSettings settings = new PhotoTourSettings("Shots", 5f, 1f, new[] { Pose("a") }).WithLightingPreset(" ");

            Assert.IsNull(settings.LightingPresetName);
        }

        [Test]
        public void DuplicatePoseNames_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new PhotoTourSettings("Shots", 5f, 1f, new[] { Pose("a"), Pose("A") }));
        }

        [Test]
        public void NoPoses_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new PhotoTourSettings("Shots", 5f, 1f, Array.Empty<PhotoPose>()));
        }

        [Test]
        public void ZeroSettleTime_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PhotoTourSettings("Shots", 5f, 0f, new[] { Pose("a") }));
        }

        [TestCase(0f)]
        [TestCase(91f)]
        public void PitchOutsideLookingDown_IsRejected(float pitch)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PhotoPose("a", 0f, 0f, 30f, pitch, 0f));
        }

        [Test]
        public void NameWithPathCharacters_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new PhotoPose("a/b", 0f, 0f, 30f, 60f, 0f));
        }

        [Test]
        public void FolderFrom_ReadsTheArgumentAfterTheFlag()
        {
            Assert.AreEqual("out", PhotoTourConfig.FolderFrom(new[] { "game.exe", PhotoTourConfig.CommandLineFlag, "out" }));
            Assert.IsNull(PhotoTourConfig.FolderFrom(new[] { "game.exe" }));
        }

        [Test]
        public void FolderFrom_FlagWithoutFolder_Fails()
        {
            Assert.Throws<InvalidOperationException>(() => PhotoTourConfig.FolderFrom(new[] { "game.exe", PhotoTourConfig.CommandLineFlag }));
        }
    }
}

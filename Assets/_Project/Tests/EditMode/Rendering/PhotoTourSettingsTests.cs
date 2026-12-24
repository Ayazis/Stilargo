using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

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
        public void TourFile_ReadsTheGraphicsPreset()
        {
            var pinned = JsonUtility.FromJson<PhotoTourConfig>("{ \"graphicsPresetName\": \"Ultra\", \"poses\": [ { \"name\": \"a\" } ] }");
            var unpinned = JsonUtility.FromJson<PhotoTourConfig>("{ \"poses\": [ { \"name\": \"a\" } ] }");

            Assert.AreEqual("Ultra", pinned.ToSettings("Shots").WithHudHidden(true).GraphicsPresetName);
            Assert.IsNull(unpinned.ToSettings("Shots").GraphicsPresetName);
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

        [Test]
        public void NewTour_HasNoShowcaseCopies()
        {
            Assert.IsFalse(new PhotoTourSettings("Shots", 5f, 1f, new[] { Pose("a") }).ShowcaseCopies.AreRequested);
            Assert.IsFalse(PhotoTourSettings.Off.ShowcaseCopies.AreRequested);
        }

        [Test]
        public void WithShowcaseCopies_KeepsTheRestOfTheTour()
        {
            PhotoTourSettings settings = new PhotoTourSettings("Shots", 5f, 1f, new[] { Pose("a") })
                .WithLightingPreset("ashenOvercast")
                .WithShowcaseCopies(new ShowcaseCopies(16, 8))
                .WithHudHidden(true);

            Assert.AreEqual(16, settings.ShowcaseCopies.Count);
            Assert.AreEqual(8, settings.ShowcaseCopies.AroundBuildingIndex);
            Assert.AreEqual("ashenOvercast", settings.LightingPresetName);
            Assert.IsTrue(settings.IsHudHidden);
        }

        [TestCase("closed", StartHouseView.Closed)]
        [TestCase("ground", StartHouseView.Ground)]
        [TestCase("Upper", StartHouseView.Upper)]
        [TestCase("asPlayed", StartHouseView.AsPlayed)]
        public void TourFile_ReadsHowTheStartHouseIsShown(string written, StartHouseView expected)
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>($"{{ \"startHouseView\": \"{written}\", \"poses\": [ {{ \"name\": \"a\" }} ] }}");

            Assert.AreEqual(expected, config.ToSettings("Shots").WithHudHidden(true).StartHouseView);
        }

        [Test]
        public void TourFile_UnknownStartHouseView_Fails()
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>("{ \"startHouseView\": \"attic\", \"poses\": [ { \"name\": \"a\" } ] }");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings("Shots"));
        }

        [TestCase("true", true)]
        [TestCase("false", false)]
        public void TourFile_ReadsWhetherTheRemainsYardIsShown(string written, bool isShown)
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>($"{{ \"isRemainsYardShown\": {written}, \"poses\": [ {{ \"name\": \"a\" }} ] }}");

            Assert.AreEqual(isShown, config.ToSettings("Shots").WithHudHidden(true).IsRemainsYardShown);
        }

        [Test]
        public void TourFile_ReadsWhatTheSoldierHolds()
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>(
                "{ \"soldier\": { \"isPlaced\": true, \"gear\": \"Knife\" }, \"poses\": [ { \"name\": \"a\" } ] }");

            Assert.AreEqual(TourGear.Knife, config.ToSettings("Shots").Soldier.Gear);
        }

        [Test]
        public void TourFile_UnknownGear_Fails()
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>(
                "{ \"soldier\": { \"isPlaced\": true, \"gear\": \"Harpoon\" }, \"poses\": [ { \"name\": \"a\" } ] }");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings("Shots"));
        }

        [Test]
        public void TourFile_ReadsShowcaseCopies()
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>(
                "{ \"showcaseCopies\": 16, \"showcaseCopiesAroundBuilding\": 8, \"poses\": [ { \"name\": \"a\" } ] }");

            ShowcaseCopies copies = config.ToSettings("Shots").ShowcaseCopies;

            Assert.AreEqual(16, copies.Count);
            Assert.AreEqual(8, copies.AroundBuildingIndex);
        }

        [Test]
        public void TourFile_WithoutShowcaseCopies_HasNone()
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>("{ \"poses\": [ { \"name\": \"a\" } ] }");

            Assert.IsFalse(config.ToSettings("Shots").ShowcaseCopies.AreRequested);
        }

        [Test]
        public void TourFile_NegativeShowcaseCopies_IsRejected()
        {
            var config = JsonUtility.FromJson<PhotoTourConfig>("{ \"showcaseCopies\": -2, \"poses\": [ { \"name\": \"a\" } ] }");

            Assert.Throws<InvalidOperationException>(() => config.ToSettings("Shots"));
        }
    }
}

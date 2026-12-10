using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class MatchLightingSettingsTests
    {
        private static LightingPreset Preset(string name)
        {
            return new LightingPreset(name, new SunLight(25f, 60f, 4500f, 100000f), FillLight.Off, 0f);
        }

        [Test]
        public void NamedPreset_IsAlwaysPicked()
        {
            var settings = new MatchLightingSettings(new[] { Preset("a"), Preset("b") }, "b");

            Assert.AreEqual("b", settings.PresetFor(new System.Random(1)).Name);
            Assert.AreEqual("b", settings.PresetFor(new System.Random(2)).Name);
        }

        [Test]
        public void RandomPreset_PicksEachPresetOverManyMatches()
        {
            var settings = new MatchLightingSettings(new[] { Preset("a"), Preset("b") }, MatchLightingSettings.RandomPresetName);
            var random = new System.Random(7);
            bool sawA = false;
            bool sawB = false;
            for (int i = 0; i < 50; i++)
            {
                string name = settings.PresetFor(random).Name;
                sawA |= name == "a";
                sawB |= name == "b";
            }

            Assert.IsTrue(sawA && sawB);
        }

        [Test]
        public void RandomPreset_NeverPicksOneLeftOut()
        {
            var settings = new MatchLightingSettings(new[] { Preset("a"), Preset("b").LeftOutOfRandom() }, MatchLightingSettings.RandomPresetName);
            var random = new System.Random(7);

            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual("a", settings.PresetFor(random).Name);
            }
        }

        [Test]
        public void PresetLeftOutOfRandom_CanStillBeAskedForByName()
        {
            var settings = new MatchLightingSettings(new[] { Preset("a"), Preset("b").LeftOutOfRandom() }, MatchLightingSettings.RandomPresetName);

            Assert.AreEqual("b", settings.Pinned("b").PresetFor(new System.Random(1)).Name);
        }

        [Test]
        public void RandomWithEveryPresetLeftOut_Throws()
        {
            Assert.Throws<ArgumentException>(() => new MatchLightingSettings(new[] { Preset("a").LeftOutOfRandom() }, MatchLightingSettings.RandomPresetName));
        }

        [Test]
        public void ConfigFromJson_ReadsWhetherAPresetIsLeftOutOfRandom()
        {
            var config = new LightingConfig();
            JsonUtility.FromJsonOverwrite(
                "{ \"presetName\": \"a\", \"presets\": [ { \"name\": \"a\" }, { \"name\": \"b\", \"isLeftOutOfRandom\": true } ] }", config);

            MatchLightingSettings settings = config.ToSettings();

            Assert.IsTrue(settings.Presets[0].IsPickedAtRandom);
            Assert.IsFalse(settings.Presets[1].IsPickedAtRandom);
        }

        [Test]
        public void UnknownPresetName_Throws()
        {
            Assert.Throws<ArgumentException>(() => new MatchLightingSettings(new[] { Preset("a") }, "b"));
        }

        [Test]
        public void DuplicateNames_Throw()
        {
            Assert.Throws<ArgumentException>(() => new MatchLightingSettings(new[] { Preset("a"), Preset("a") }, "a"));
        }

        [Test]
        public void SunBelowHorizon_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SunLight(0f, 0f, 4500f, 1000f));
        }

        [Test]
        public void FillAtZeroLux_IsOff()
        {
            Assert.IsFalse(new FillLight(0f, 3400f).IsOn);
            Assert.IsTrue(new FillLight(10f, 3400f).IsOn);
        }

        [Test]
        public void EmptyConfig_IsInvalid()
        {
            Assert.Throws<InvalidOperationException>(() => new LightingConfig().ToSettings());
        }

        [Test]
        public void ShippedFile_Loads()
        {
            MatchLightingSettings settings = LightingConfig.Load();

            Assert.GreaterOrEqual(settings.Presets.Count, 1);
        }

        [Test]
        public void Pinned_AlwaysUsesTheNamedPresetAndKeepsBounceLight()
        {
            var random = new MatchLightingSettings(new[] { Preset("a"), Preset("b") }, MatchLightingSettings.RandomPresetName)
                .WithBounceLight(false, true);

            MatchLightingSettings pinned = random.Pinned("b");

            Assert.AreEqual("b", pinned.PresetFor(new System.Random(0)).Name);
            Assert.IsFalse(pinned.IsScreenSpaceGlobalIlluminationEnabled);
            Assert.IsTrue(pinned.AreBlockReflectionProbesEnabled);
        }

        [Test]
        public void Pinned_RejectsAnUnknownPreset()
        {
            var settings = new MatchLightingSettings(new[] { Preset("a") }, "a");

            Assert.Throws<ArgumentException>(() => settings.Pinned("b"));
        }

        [Test]
        public void ConfigFromJson_ReadsPresetAndProbes()
        {
            var config = new LightingConfig();
            JsonUtility.FromJsonOverwrite(
                "{ \"presetName\": \"dusk\", \"probeHeightMetres\": 9, \"isScreenSpaceGlobalIlluminationEnabled\": false, \"presets\": [ { \"name\": \"dusk\", \"sunPitchDegrees\": 8, \"fillIlluminanceLux\": 500 } ] }", config);

            MatchLightingSettings settings = config.ToSettings();
            LightingPreset preset = settings.PresetFor(new System.Random(0));

            Assert.AreEqual(8f, preset.Sun.PitchDegrees);
            Assert.IsTrue(preset.Fill.IsOn);
            Assert.AreEqual(9f, settings.ProbeHeightMetres);
            Assert.IsFalse(settings.IsScreenSpaceGlobalIlluminationEnabled);
        }
    }
}

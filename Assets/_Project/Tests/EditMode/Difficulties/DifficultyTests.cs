using System;
using System.IO;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Difficulties;
using Stilargo.Core.Fog;
using Stilargo.Core.Hud;
using Stilargo.Core.Input;
using Stilargo.Core.Mutants;
using Stilargo.Core.Scenarios;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Difficulties
{
    public sealed class DifficultyTests
    {
        private const float SoldierHealth = 250f;

        private DifficultyLevels _levels;
        private FakeStore _store;

        [SetUp]
        public void SetUp()
        {
            _levels = DifficultyConfig.Load();
            _store = new FakeStore();
        }

        [Test]
        public void NormalLeavesEverySettingAsItsOwnFileSays()
        {
            MutantSettings mutants = Mutants("Normal");
            PharmacySettings pharmacy = Pharmacy("Normal");
            MutantSettings plainMutants = MutantsConfig.Load();
            PharmacySettings plainPharmacy = PharmacyConfig.Load();

            Assert.AreEqual("Normal", _levels.Default.Name);
            Assert.AreEqual(plainMutants.DamagePerHit, mutants.DamagePerHit);
            Assert.AreEqual(plainMutants.SightRangeMetres, mutants.SightRangeMetres);
            Assert.AreEqual(plainMutants.DetectionSeconds, mutants.DetectionSeconds);
            Assert.AreEqual(plainMutants.SearchSeconds, mutants.SearchSeconds);
            Assert.AreEqual(plainPharmacy.MutantInspectSeconds, pharmacy.MutantInspectSeconds);
            Assert.AreEqual(plainPharmacy.CompanionSecondsPerStage, pharmacy.CompanionSecondsPerStage);
            Assert.AreEqual(plainPharmacy.Siege.MutantsPerWave, pharmacy.Siege.MutantsPerWave);
            Assert.AreEqual(plainPharmacy.Flashlight.NoticeSeconds, pharmacy.Flashlight.NoticeSeconds);
        }

        [TestCase("Easy", "Normal")]
        [TestCase("Normal", "Hard")]
        public void EveryLevelIsHarderThanTheOneBefore(string easier, string harder)
        {
            Assert.Less(Mutants(easier).DamagePerHit, Mutants(harder).DamagePerHit);
            Assert.Less(Mutants(easier).SightRangeMetres, Mutants(harder).SightRangeMetres);
            Assert.Greater(Mutants(easier).DetectionSeconds, Mutants(harder).DetectionSeconds);
            Assert.Greater(Mutants(easier).SearchSeconds, Mutants(harder).SearchSeconds);
            Assert.Greater(Pharmacy(easier).MutantInspectSeconds, Pharmacy(harder).MutantInspectSeconds);
            Assert.Greater(Pharmacy(easier).CompanionSecondsPerStage, Pharmacy(harder).CompanionSecondsPerStage);
            Assert.Less(Pharmacy(easier).Siege.MutantsPerWave, Pharmacy(harder).Siege.MutantsPerWave);
        }

        [TestCase("Easy", true)]
        [TestCase("Normal", false)]
        public void OnlyEasyForgivesAHitAtTheStart(string level, bool survives)
        {
            float startHealth = SoldierHealth * PharmacyConfig.Load().StartHealthFraction;

            Assert.AreEqual(survives, startHealth > Mutants(level).DamagePerHit);
        }

        [TestCase("Story", true)]
        [TestCase("Easy", false)]
        [TestCase("Normal", false)]
        [TestCase("Hard", false)]
        public void OnlyStoryKeepsThePlayerAndTheCompanionSafe(string level, bool isSafe)
        {
            var combat = new CombatSettings();
            DifficultyAdjustment.Apply(_levels.Find(level), combat);

            Assert.AreEqual(isSafe, combat.Player.IsInvulnerable);
            Assert.IsFalse(combat.Enemy.IsInvulnerable);
            Assert.AreEqual(isSafe, Pharmacy(level).IsCompanionStable);
        }

        [Test]
        public void AWaveAlwaysHasAMutant()
        {
            var pharmacy = new PharmacySettings();
            DifficultyAdjustment.Apply(new DifficultyLevel("Calm", string.Empty).WithScenario(1f, -50), pharmacy);

            Assert.AreEqual(1, pharmacy.Siege.MutantsPerWave);
        }

        [Test]
        public void APickIsSavedAndCountsFromTheNextMatch()
        {
            var choice = new DifficultyChoice(_levels, _store);
            choice.PickNext();

            Assert.AreEqual("Normal", choice.Current.Name);
            Assert.IsTrue(choice.NeedsRestart);
            Assert.AreEqual("Hard", new DifficultyChoice(_levels, _store).Current.Name);
        }

        [Test]
        public void PickingStoryProtectsTheRunningMatchAtOnce()
        {
            var choice = new DifficultyChoice(_levels, _store);
            var combat = new CombatSettings();
            var pharmacy = new PharmacySettings();
            choice.PickChanged += () => DifficultyAdjustment.ApplyProtection(choice, combat, pharmacy);

            PickUntil(choice, "Story");
            Assert.IsTrue(combat.Player.IsInvulnerable);
            Assert.IsTrue(pharmacy.IsCompanionStable);

            PickUntil(choice, "Normal");
            Assert.IsFalse(combat.Player.IsInvulnerable);
            Assert.IsFalse(pharmacy.IsCompanionStable);
        }

        [Test]
        public void AMatchStartedOnStoryStaysProtectedUntilTheRestart()
        {
            _store.Save("Story");
            var choice = new DifficultyChoice(_levels, _store);
            var combat = new CombatSettings();

            PickUntil(choice, "Hard");
            DifficultyAdjustment.ApplyProtection(choice, combat, new PharmacySettings());

            Assert.IsTrue(combat.Player.IsInvulnerable);
        }

        [Test]
        public void PickingGoesRoundToTheSameLevel()
        {
            var choice = new DifficultyChoice(_levels, _store);
            choice.PickNext();
            choice.PickNext();
            Assert.AreEqual("Story", choice.Picked.Name);
            choice.PickNext();
            choice.PickNext();

            Assert.IsFalse(choice.NeedsRestart);
        }

        [Test]
        public void ASavedLevelThatNoLongerExistsFallsBackToTheDefault()
        {
            _store.Save("Nightmare");

            Assert.AreSame(_levels.Default, new DifficultyChoice(_levels, _store).Current);
        }

        [Test]
        public void TheMenuSaysWhenARestartIsNeeded()
        {
            GameOptions options = new GameOptions(new CameraControlChoice(), new VisibilityGrid(4, 4, 1f))
                .WithDifficulty(new DifficultyChoice(_levels, _store));
            Assert.AreEqual("Difficulty: Normal", options.DifficultyLabel);

            options.NextDifficulty();

            Assert.AreEqual("Difficulty: Hard", options.DifficultyLabel);
            StringAssert.EndsWith(GameOptions.DifficultyRestartNote, options.DifficultyDescription);

            options.NextDifficulty();

            Assert.AreEqual("Difficulty: Story", options.DifficultyLabel);
            StringAssert.EndsWith(GameOptions.GodModeNote, options.DifficultyDescription);
        }

        [Test]
        public void TheFileKeepsTheName()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), DifficultyFile.FileName);
            try
            {
                Assert.IsFalse(new DifficultyFile(path).TryLoad(out _));
                new DifficultyFile(path).Save("Hard");

                Assert.IsTrue(new DifficultyFile(path).TryLoad(out string name));
                Assert.AreEqual("Hard", name);
            }
            finally
            {
                Directory.Delete(Path.GetDirectoryName(path), true);
            }
        }

        [TestCase("{ \"defaultLevel\": \"Normal\" }")]
        [TestCase("{ \"defaultLevel\": \"A\", \"levels\": [ { \"name\": \"A\", \"mutantDamageMultiplier\": -1 } ] }")]
        [TestCase("{ \"defaultLevel\": \"A\", \"levels\": [ { \"name\": \"A\" }, { \"name\": \"A\" } ] }")]
        public void AFileThatMakesNoSenseIsRefused(string json)
        {
            var exception = Assert.Throws<InvalidOperationException>(() => JsonUtility.FromJson<DifficultyConfig>(json).ToLevels());
            StringAssert.Contains(DifficultyConfig.FileName, exception.Message);
        }

        private static void PickUntil(DifficultyChoice choice, string name)
        {
            do
            {
                choice.PickNext();
            }
            while (choice.Picked.Name != name);
        }

        private MutantSettings Mutants(string level)
        {
            MutantSettings settings = MutantsConfig.Load();
            DifficultyAdjustment.Apply(_levels.Find(level), settings);
            return settings;
        }

        private PharmacySettings Pharmacy(string level)
        {
            PharmacySettings settings = PharmacyConfig.Load();
            DifficultyAdjustment.Apply(_levels.Find(level), settings);
            return settings;
        }

        private sealed class FakeStore : IDifficultyStore
        {
            private string _name;

            public bool TryLoad(out string name)
            {
                name = _name;
                return name != null;
            }

            public void Save(string name)
            {
                _name = name;
            }
        }
    }
}

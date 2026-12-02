using System;
using NUnit.Framework;
using Stilargo.Core.Rival;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class AiProfileTests
    {
        private const float Tolerance = 0.0001f;

        private RivalTestWorld _test;
        private AiProfiles _profiles;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            var styles = new[]
            {
                new AiStyle("Balanced"),
                new AiStyle("Aggressive").WithAttack(2f, 1f, 1.5f).WithDefence(0.5f, 1f, 0.5f),
            };
            var difficulties = new[]
            {
                new AiDifficulty("Medium"),
                new AiDifficulty("Hard").WithTiming(0.5f, 1f, 1f).WithMemory(2f),
            };
            _profiles = new AiProfiles(styles, difficulties);
        }

        [Test]
        public void Style_MultipliesTheBaseScores()
        {
            RivalScoreSettings scores = _profiles.Styles[1].Apply(new RivalScoreSettings());

            Assert.AreEqual(RivalScoreSettings.DefaultRaid * 2f, scores.Raid, Tolerance);
            Assert.AreEqual(RivalScoreSettings.DefaultContestHill * 1.5f, scores.ContestHill, Tolerance);
            Assert.AreEqual(RivalScoreSettings.DefaultDefendHouse * 0.5f, scores.DefendHouse, Tolerance);
            Assert.AreEqual(RivalScoreSettings.DefaultScavenge, scores.Scavenge, Tolerance);
        }

        [Test]
        public void Difficulty_MultipliesTheBaseDecisionsAndTakesTheStylesOdds()
        {
            RivalDecisionSettings decisions = _profiles.Difficulties[1].Apply(new RivalDecisionSettings(), _profiles.Styles[1]);

            Assert.AreEqual(RivalDecisionSettings.DefaultReconsiderSeconds * 0.5f, decisions.ReconsiderSeconds, Tolerance);
            Assert.AreEqual(RivalDecisionSettings.DefaultEnemyMemorySeconds * 2f, decisions.EnemyMemorySeconds, Tolerance);
            Assert.AreEqual(RivalDecisionSettings.DefaultAttackRatio * 0.5f, decisions.AttackRatio, Tolerance);
        }

        [Test]
        public void Profile_ChangesOnlyItsOwnWorldsSettings()
        {
            RivalSettings shared = _test.World.Settings;
            var profile = new AiCommanderProfile(_test.World, _profiles, new AiProfileChoice("Balanced", "Medium"));

            profile.NextStyle();

            Assert.AreEqual("Aggressive", profile.StyleName);
            Assert.AreEqual(shared.Scores.Raid * 2f, _test.World.Settings.Scores.Raid, Tolerance);
            Assert.AreNotSame(shared, _test.World.Settings);
            Assert.AreEqual(RivalScoreSettings.DefaultRaid, shared.Scores.Raid, Tolerance);
        }

        [Test]
        public void Profile_CyclingRoundDoesNotStackMultipliers()
        {
            RivalSettings shared = _test.World.Settings;
            var profile = new AiCommanderProfile(_test.World, _profiles, new AiProfileChoice("Balanced", "Medium"));

            profile.NextStyle();
            profile.NextStyle();
            profile.NextDifficulty();
            profile.NextDifficulty();

            Assert.AreEqual("Balanced", profile.StyleName);
            Assert.AreEqual("Medium", profile.DifficultyName);
            Assert.AreEqual(shared.Scores.Raid, _test.World.Settings.Scores.Raid, Tolerance);
            Assert.AreEqual(shared.Decisions.ReconsiderSeconds, _test.World.Settings.Decisions.ReconsiderSeconds, Tolerance);
        }

        [Test]
        public void Profiles_FindNamesIgnoringCase()
        {
            Assert.AreEqual(1, _profiles.IndexOfStyle("aggressive"));
        }

        [Test]
        public void Profiles_RejectAnUnknownStart()
        {
            Assert.Throws<ArgumentException>(() =>
                _profiles.WithStarts(new AiProfileChoice("Sneaky", "Medium"), new AiProfileChoice("Balanced", "Medium")));
        }

        [Test]
        public void Profiles_RejectDuplicateNames()
        {
            Assert.Throws<ArgumentException>(() =>
                new AiProfiles(new[] { new AiStyle("A"), new AiStyle("a") }, new[] { new AiDifficulty("Medium") }));
        }
    }
}

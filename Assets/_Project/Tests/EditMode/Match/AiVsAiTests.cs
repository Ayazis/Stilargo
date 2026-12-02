using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Match;
using Stilargo.Core.Rival;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Rival;

namespace Stilargo.Tests.EditMode.Match
{
    public sealed class AiVsAiTests
    {
        private const float LogIntervalSeconds = 5f;

        private static readonly IReadOnlyList<ICombatTarget> Nobody = Array.Empty<ICombatTarget>();

        private RivalTestWorld _rivalSide;
        private RivalTestWorld _playerSide;
        private RivalBrain _rival;
        private RivalBrain _playerCommander;
        private FakeRivalSpender _playerSpender;
        private List<string> _lines;

        [SetUp]
        public void SetUp()
        {
            _rivalSide = new RivalTestWorld();
            _playerSide = new RivalTestWorld();
            _rival = new RivalBrain(_rivalSide.World, _rivalSide.Strategies, new FakeRivalSpender());
            _playerSpender = new FakeRivalSpender();
            _playerCommander = new RivalBrain(_playerSide.World, _playerSide.Strategies, _playerSpender);
            _lines = new List<string>();
        }

        [Test]
        public void Settings_AreOffByDefault()
        {
            Assert.IsFalse(new AiVsAiSettings().IsEnabled);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(AiVsAiSettings.MaxTimeScale + 1f)]
        public void Settings_RejectATimeScaleOutOfRange(float timeScale)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AiVsAiSettings().WithTimeScale(timeScale));
        }

        [Test]
        public void Settings_RejectANonPositiveLogInterval()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AiVsAiSettings().WithLogInterval(0f));
        }

        [Test]
        public void HillMatch_WhileTheSwitchIsOn_TicksThePlayerCommanderToo()
        {
            var aiVsAi = new AiVsAiSwitch(_playerCommander);
            HillMatch match = CreateMatch().WithPlayerCommander(aiVsAi);
            aiVsAi.TurnOn();

            match.Tick(RivalTestWorld.ReconsiderSeconds, AliveUnit(), Nobody);

            Assert.AreEqual(1, _playerSpender.Calls);
        }

        [Test]
        public void HillMatch_WhileTheSwitchIsOff_LeavesThePlayerCommanderAlone()
        {
            var aiVsAi = new AiVsAiSwitch(_playerCommander);
            HillMatch match = CreateMatch().WithPlayerCommander(aiVsAi);
            aiVsAi.TurnOn();
            aiVsAi.TurnOff();

            match.Tick(RivalTestWorld.ReconsiderSeconds, AliveUnit(), Nobody);

            Assert.AreEqual(0, _playerSpender.Calls);
        }

        [Test]
        public void HillMatch_RefusesTheRivalAsPlayerCommander()
        {
            HillMatch match = CreateMatch();

            Assert.Throws<ArgumentException>(() => match.WithPlayerCommander(new AiVsAiSwitch(_rival)));
        }

        [Test]
        public void Switch_StartsTheCommanderTheFirstTimeItIsTurnedOn()
        {
            var aiVsAi = new AiVsAiSwitch(_playerCommander);
            Assert.IsNull(_playerCommander.Current);

            aiVsAi.Toggle();
            aiVsAi.Toggle();
            aiVsAi.Toggle();

            Assert.IsTrue(aiVsAi.IsOn);
            Assert.IsNotNull(_playerCommander.Current);
        }

        [Test]
        public void Switch_RaisesChangedOnlyWhenItFlips()
        {
            var aiVsAi = new AiVsAiSwitch(_playerCommander);
            var changes = new List<bool>();
            aiVsAi.Changed += changes.Add;

            aiVsAi.TurnOn();
            aiVsAi.TurnOn();
            aiVsAi.TurnOff();

            CollectionAssert.AreEqual(new[] { true, false }, changes);
        }

        [Test]
        public void Chronicle_WritesEachSidesPlanAndAStatusLineEveryInterval()
        {
            MatchChronicle chronicle = CreateChronicle();
            _rival.Start();
            _playerCommander.Start();
            int plans = _lines.Count;

            chronicle.Tick(0f);
            chronicle.Tick(LogIntervalSeconds / 2f);
            chronicle.Tick(LogIntervalSeconds);

            Assert.AreEqual(2, plans);
            Assert.AreEqual(plans + 2, _lines.Count);
            StringAssert.Contains("Blue:", _lines[_lines.Count - 1]);
            StringAssert.Contains("Red:", _lines[_lines.Count - 1]);
        }

        [Test]
        public void Chronicle_Conclude_WritesTheResult()
        {
            MatchChronicle chronicle = CreateChronicle();

            chronicle.Conclude(MatchOutcome.Won);

            StringAssert.Contains("result for Blue: Won", _lines[_lines.Count - 1]);
        }

        [Test]
        public void Chronicle_NotesASideBeingWipedOutOnce()
        {
            MatchChronicle chronicle = CreateChronicle();
            foreach (FakeRivalUnit unit in _rivalSide.Units)
            {
                unit.IsAlive = false;
            }

            chronicle.Tick(0f);
            chronicle.Tick(0f);

            Assert.AreEqual(1, _lines.FindAll(line => line.Contains("Red has no soldiers left")).Count);
        }

        private HillMatch CreateMatch()
        {
            _rival.Start();
            return new HillMatch(_rivalSide.Hill, _rival, new MatchReferee(_rivalSide.Hill, _rivalSide.Claim));
        }

        private MatchChronicle CreateChronicle()
        {
            var player = new SideStatus("Blue", _playerCommander, _playerSide.Claim);
            var rival = new SideStatus("Red", _rival, _rivalSide.RivalClaim);
            return new MatchChronicle(_rivalSide.Hill, player, rival).WritingTo(_lines.Add).Every(LogIntervalSeconds);
        }

        private static IReadOnlyList<ICombatTarget> AliveUnit()
        {
            return new ICombatTarget[] { new FakeCombatTarget(RivalTestWorld.PlayerEntry, 1f) };
        }
    }
}

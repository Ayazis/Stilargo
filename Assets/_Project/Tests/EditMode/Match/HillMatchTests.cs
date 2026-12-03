using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Hill;
using Stilargo.Core.Match;
using Stilargo.Core.Rival;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Rival;

namespace Stilargo.Tests.EditMode.Match
{
    public sealed class HillMatchTests
    {
        private static readonly IReadOnlyList<ICombatTarget> Nobody = Array.Empty<ICombatTarget>();

        private RivalTestWorld _test;
        private FakeRivalSpender _spender;
        private RivalBrain _brain;
        private MatchReferee _referee;
        private HillMatch _match;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            _spender = new FakeRivalSpender();
            _brain = new RivalBrain(_test.World, _test.Strategies, _spender);
            _brain.Start();
            _referee = _test.CreateReferee();
            _match = new HillMatch(_test.Hill, _brain, _referee);
        }

        [Test]
        public void Tick_PaysTheHillsHolderAndAdvancesTheClock()
        {
            var playerWallet = new Wallet();
            _match.WithHillReward(new HillReward(_test.Hill, playerWallet, _test.RivalWallet));
            int rivalBefore = _test.RivalWallet.Balance;
            int expected = (int)(3f * _test.Hill.Settings.HolderMoneyPerSecond);

            _match.Tick(3f, PlayerOnHill(), Nobody);

            Assert.AreEqual(expected, playerWallet.Balance);
            Assert.AreEqual(rivalBefore, _test.RivalWallet.Balance);
            Assert.AreEqual(3f, _referee.Clock.ElapsedSeconds);
        }

        [Test]
        public void HillReward_PaysNobodyWhileContested()
        {
            var playerWallet = new Wallet();
            var rivalWallet = new Wallet();
            var reward = new HillReward(_test.Hill, playerWallet, rivalWallet);
            _test.Hill.Tick(0f, PlayerOnHill(), PlayerOnHill());

            reward.Tick(5f);

            Assert.AreEqual(0, playerWallet.Balance);
            Assert.AreEqual(0, rivalWallet.Balance);
        }

        [Test]
        public void HillReward_PaysTheRivalWhileItHoldsTheHill()
        {
            var playerWallet = new Wallet();
            var rivalWallet = new Wallet();
            var reward = new HillReward(_test.Hill, playerWallet, rivalWallet);
            _test.Hill.Tick(0f, Nobody, PlayerOnHill());

            reward.Tick(2.5f);

            Assert.AreEqual(2, rivalWallet.Balance);
            Assert.AreEqual(0, playerWallet.Balance);
        }

        [Test]
        public void Tick_RunsTheHillAndTheRival()
        {
            _match.Tick(RivalTestWorld.ReconsiderSeconds, PlayerOnHill(), Nobody);

            Assert.AreEqual(HillState.HeldByPlayer, _test.Hill.State);
            Assert.AreEqual(1, _spender.Calls);
        }

        [Test]
        public void Tick_AfterTheMatchIsDecided_StopsEverything()
        {
            _match.Tick(RivalTestWorld.MatchTimeLimitSeconds, PlayerOnHill(), Nobody);
            Assert.AreEqual(MatchOutcome.Lost, _referee.Outcome);
            IRivalStrategy before = _brain.Current;
            float held = _test.Hill.HeldSeconds;

            _match.Tick(RivalTestWorld.MinCommitSeconds, Nobody, Nobody);

            Assert.AreSame(before, _brain.Current);
            Assert.AreEqual(held, _test.Hill.HeldSeconds);
            Assert.AreEqual(HillState.HeldByPlayer, _test.Hill.State);
        }

        private static IReadOnlyList<ICombatTarget> PlayerOnHill()
        {
            return new ICombatTarget[] { new FakeCombatTarget(RivalTestWorld.HillCenter, 1f) };
        }
    }
}

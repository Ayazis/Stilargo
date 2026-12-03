using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Rival;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalBrainTests
    {
        private RivalTestWorld _test;
        private FakeRivalSpender _spender;
        private RivalBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            _spender = new FakeRivalSpender();
            _brain = new RivalBrain(_test.World, _test.Strategies, _spender);
        }

        [Test]
        public void Start_EntersTheBestScoringStrategy()
        {
            var changes = new List<IRivalStrategy>();
            _brain.StrategyChanged += changes.Add;

            _brain.Start();

            // A free building close to home is worth more than anything else at the start.
            Assert.AreSame(_test.Strategies.ClaimHouse, _brain.Current);
            CollectionAssert.AreEqual(new[] { _test.Strategies.ClaimHouse }, changes);
            Assert.IsTrue(_test.Units[0].IsBoundFor(_test.FreeBuilding));
        }

        [Test]
        public void Start_Twice_Throws()
        {
            _brain.Start();

            Assert.Throws<InvalidOperationException>(() => _brain.Start());
        }

        [Test]
        public void Tick_BeforeStart_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => _brain.Tick(0.1f));
        }

        [Test]
        public void Tick_InvalidDelta_Throws()
        {
            _brain.Start();

            Assert.Throws<ArgumentOutOfRangeException>(() => _brain.Tick(float.NaN));
        }

        [Test]
        public void Tick_CurrentStrategyRunsOutOfWork_SwitchesAtTheNextLook()
        {
            _brain.Start();
            _test.ArriveAll();
            _brain.Tick(0.1f);
            Assert.IsTrue(_test.RivalClaim.IsClaimed);

            _brain.Tick(RivalTestWorld.ReconsiderSeconds);

            Assert.AreNotSame(_test.Strategies.ClaimHouse, _brain.Current);
        }

        [Test]
        public void Tick_SlightlyBetterStrategy_WaitsForTheCommitTime()
        {
            _test.Settings.Economy.WithGrowth(8, 0, 60f);
            _test.Settings.Scores.WithHillScores(0.5f, 0.6f);
            _test.Settings.Decisions.WithTiming(RivalTestWorld.ReconsiderSeconds, RivalTestWorld.MinCommitSeconds, 0.05f);
            _brain.Start();
            Assert.AreSame(_test.Strategies.ContestHill, _brain.Current);
            _test.ClaimHouse();

            // Raiding the now-known house scores 0.6 against the hill's 0.5: clearly better, but not yet allowed.
            _brain.Tick(RivalTestWorld.ReconsiderSeconds);
            Assert.AreSame(_test.Strategies.ContestHill, _brain.Current);

            _brain.Tick(RivalTestWorld.MinCommitSeconds);

            Assert.AreSame(_test.Strategies.RaidHouse, _brain.Current);
        }

        [Test]
        public void Tick_AsksTheSpenderAtEachLook()
        {
            _brain.Start();

            _brain.Tick(RivalTestWorld.ReconsiderSeconds / 2f);
            Assert.AreEqual(0, _spender.Calls);
            _brain.Tick(RivalTestWorld.ReconsiderSeconds / 2f);

            Assert.AreEqual(1, _spender.Calls);
        }

        [Test]
        public void Tick_BadlyHurtUnit_IsWithdrawnAndFallsBack()
        {
            _brain.Start();
            FakeRivalUnit hurt = _test.Units[0];
            hurt.Position = RivalTestWorld.HillCenter;
            hurt.HealthFraction = 0.1f;

            _brain.Tick(0.1f);

            Assert.IsTrue(_test.Squad.IsWithdrawn(hurt));
            Assert.AreEqual(RivalTestWorld.Start, hurt.FakeOrders.LastTarget);
        }

        [Test]
        public void Tick_BadlyHurtUnitWithABase_GarrisonsIt()
        {
            ClaimedHouse home = _test.ClaimRivalHouse();
            _brain.Start();
            _test.Units[0].HealthFraction = 0.1f;

            _brain.Tick(0.1f);

            Assert.IsTrue(_test.Units[0].IsBoundFor(home.Building));
        }

        [Test]
        public void Tick_UnitsPickUpAndDeliverLootToTheRivalWallet()
        {
            _brain.Start();
            FakeRivalUnit unit = _test.Units[0];
            unit.Position = RivalTestWorld.CachePosition;

            _brain.Tick(0.1f);
            Assert.IsTrue(_test.Cache.IsLooted);
            unit.Position = RivalTestWorld.Start;
            _brain.Tick(0.1f);

            Assert.AreEqual(RivalTestWorld.CacheValue, _test.RivalWallet.Balance);
        }

        [Test]
        public void Tick_WholeSquadDead_DoesNothing()
        {
            _brain.Start();
            IRivalStrategy before = _brain.Current;
            foreach (FakeRivalUnit unit in _test.Units)
            {
                unit.IsAlive = false;
            }

            _brain.Tick(RivalTestWorld.MinCommitSeconds);

            Assert.AreSame(before, _brain.Current);
            Assert.AreEqual(0, _spender.Calls);
            Assert.IsTrue(_brain.IsDefeated);
        }

        [Test]
        public void IsDefeated_FalseWhileAnyUnitLives()
        {
            _test.Units[0].IsAlive = false;

            Assert.IsFalse(_brain.IsDefeated);
        }

        [Test]
        public void Recruit_JoinsTheSquadAndTakesOrders()
        {
            _test.Settings.Economy.WithGrowth(8, 0, 60f);
            _test.Settings.Scores.WithHillScores(0.5f, 0.6f);
            _brain.Start();
            var recruit = new FakeRivalUnit(new Vector3(5f, 0f, 0f));

            _test.Squad.Add(recruit);
            _brain.Tick(0.1f);

            Assert.IsTrue(_test.Hill.Zone.Contains(recruit.FakeOrders.LastTarget));
        }
    }
}

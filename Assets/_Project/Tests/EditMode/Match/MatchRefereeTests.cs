using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Match;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Match
{
    public sealed class MatchRefereeTests
    {
        private const int TownBuildings = 3;
        private const float TimeLimitSeconds = 60f;
        private const float UnitHealth = 1f;

        private static readonly IReadOnlyList<ICombatTarget> Nobody = Array.Empty<ICombatTarget>();

        private HouseClaim _claim;
        private HouseClaim _rivalClaim;
        private MatchClock _clock;
        private TerritoryShare _territory;
        private MatchReferee _referee;
        private List<MatchOutcome> _decisions;

        [SetUp]
        public void SetUp()
        {
            _claim = FortificationTestHouse.CreateClaim(FortificationTestHouse.CreateDropOff());
            _rivalClaim = new HouseClaim(Team.Red, _claim.Ledger);
            _clock = new MatchClock(new MatchSettings().WithTimeLimit(TimeLimitSeconds));
            _territory = new TerritoryShare(_claim.Ledger, TownBuildings);
            _referee = new MatchReferee(_territory, _clock, _claim);
            _decisions = new List<MatchOutcome>();
            _referee.Decided += _decisions.Add;
        }

        [Test]
        public void StartsUndecided()
        {
            _referee.Review(Alive());

            Assert.IsFalse(_referee.IsDecided);
            Assert.AreEqual(MatchEnding.None, _referee.Ending);
        }

        [Test]
        public void OwningEveryBuilding_Wins()
        {
            ClaimBuildings(_claim, TownBuildings);

            _referee.Review(Alive());

            Assert.AreEqual(MatchOutcome.Won, _referee.Outcome);
            Assert.AreEqual(MatchEnding.PlayerTookEveryBuilding, _referee.Ending);
        }

        [Test]
        public void TheRivalOwningEveryBuilding_Loses()
        {
            ClaimBuildings(_rivalClaim, TownBuildings);

            _referee.Review(Alive());

            Assert.AreEqual(MatchOutcome.Lost, _referee.Outcome);
            Assert.AreEqual(MatchEnding.RivalTookEveryBuilding, _referee.Ending);
        }

        [Test]
        public void TimeUp_WithMoreTerritory_Wins()
        {
            ClaimBuildings(_claim, 2);
            ClaimBuildings(_rivalClaim, 1);

            _clock.Tick(TimeLimitSeconds);
            _referee.Review(Alive());

            Assert.AreEqual(MatchOutcome.Won, _referee.Outcome);
            Assert.AreEqual(MatchEnding.PlayerHadMoreTerritory, _referee.Ending);
        }

        [Test]
        public void TimeUp_WithATie_Loses()
        {
            ClaimBuildings(_claim, 1);
            ClaimBuildings(_rivalClaim, 1);

            _clock.Tick(TimeLimitSeconds);
            _referee.Review(Alive());

            Assert.AreEqual(MatchOutcome.Lost, _referee.Outcome);
            Assert.AreEqual(MatchEnding.RivalHadAtLeastAsMuchTerritory, _referee.Ending);
        }

        [Test]
        public void BeforeTimeUp_MoreTerritoryDecidesNothing()
        {
            ClaimBuildings(_claim, 2);

            _clock.Tick(TimeLimitSeconds - 1f);
            _referee.Review(Alive());

            Assert.IsFalse(_referee.IsDecided);
        }

        [Test]
        public void NoHouseButAUnitAlive_DoesNotLose()
        {
            _referee.Review(Alive());

            Assert.IsFalse(_referee.IsDecided);
        }

        [Test]
        public void HouseButNoUnitsAlive_DoesNotLose()
        {
            ClaimBuildings(_claim, 1);

            _referee.Review(new[] { DeadUnit() });

            Assert.IsFalse(_referee.IsDecided);
        }

        [Test]
        public void NoHouseAndNoUnitsAlive_Loses()
        {
            _referee.Review(new[] { DeadUnit() });

            Assert.AreEqual(MatchOutcome.Lost, _referee.Outcome);
            Assert.AreEqual(MatchEnding.PlayerWipedOut, _referee.Ending);
            CollectionAssert.AreEqual(new[] { MatchOutcome.Lost }, _decisions);
        }

        [Test]
        public void LastHouseDestroyedAndNoUnits_Loses()
        {
            ClaimBuildings(_claim, 1);
            ClaimedHouse house = _claim.House;

            house.TakeDamage(house.MaxHealth);
            _referee.Review(Nobody);

            Assert.AreEqual(MatchOutcome.Lost, _referee.Outcome);
        }

        [Test]
        public void FirstResultIsFinal()
        {
            ClaimBuildings(_claim, TownBuildings);
            _referee.Review(Alive());

            _claim.House.TakeDamage(_claim.House.MaxHealth);
            _clock.Tick(TimeLimitSeconds);
            _referee.Review(Nobody);

            Assert.AreEqual(MatchOutcome.Won, _referee.Outcome);
            Assert.AreEqual(1, _decisions.Count);
        }

        [Test]
        public void TerritoryShare_CountsStandingOwnedBuildings()
        {
            ClaimBuildings(_claim, 2);
            _claim.House.TakeDamage(_claim.House.MaxHealth);

            Assert.AreEqual(1, _territory.OwnedBy(Team.Blue));
            Assert.AreEqual(1f / TownBuildings, _territory.ShareOf(Team.Blue), 0.0001f);
            Assert.IsFalse(_territory.OwnsEverything(Team.Blue));
        }

        [Test]
        public void MatchClock_StopsAtTheLimit()
        {
            _clock.Tick(TimeLimitSeconds * 2f);

            Assert.IsTrue(_clock.IsOver);
            Assert.AreEqual(0f, _clock.RemainingSeconds);
            Assert.AreEqual(TimeLimitSeconds, _clock.ElapsedSeconds);
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchReferee(null, _clock, _claim));
            Assert.Throws<ArgumentNullException>(() => new MatchReferee(_territory, null, _claim));
            Assert.Throws<ArgumentNullException>(() => new MatchReferee(_territory, _clock, null));
            Assert.Throws<ArgumentNullException>(() => _referee.Review(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerritoryShare(_claim.Ledger, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchSettings().WithTimeLimit(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _clock.Tick(-1f));
        }

        private static void ClaimBuildings(HouseClaim claim, int count)
        {
            for (int building = 0; building < count; building++)
            {
                claim.TryClaim(FortificationTestHouse.CreateBuilding());
            }
        }

        private static IReadOnlyList<ICombatTarget> Alive()
        {
            return new ICombatTarget[] { new FakeCombatTarget(Vector3.Zero, UnitHealth) };
        }

        private static ICombatTarget DeadUnit()
        {
            var unit = new FakeCombatTarget(Vector3.Zero, UnitHealth);
            unit.TakeDamage(UnitHealth);
            return unit;
        }
    }
}

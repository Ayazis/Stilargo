using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Fog;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hill;
using Stilargo.Core.Match;
using Stilargo.Core.Rival;
using Stilargo.Core.Scavenging;
using Stilargo.Core.Territory;
using Stilargo.Core.Training;
using Stilargo.Core.Soldiers;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Territory;
using Stilargo.Tests.EditMode.Training;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class RivalTerritoryTests
    {
        private const float MatchSeconds = 100f;

        private TerritoryTestTown _town;
        private MatchClock _clock;
        private RivalSettings _settings;
        private List<ICombatTarget> _mutants;
        private RivalIntel _intel;
        private RivalWorld _world;

        [SetUp]
        public void SetUp()
        {
            _town = new TerritoryTestTown();
            _clock = new MatchClock(new MatchSettings().WithTimeLimit(MatchSeconds));
            _settings = new RivalSettings();
            _mutants = new List<ICombatTarget>();
            _intel = new RivalIntel(new List<ICombatTarget>(), new FakeVisibilityQuery(), 30f).WatchMutants(_mutants);
            var buildings = new List<GarrisonBuilding> { _town.West1, _town.West2, _town.Middle, _town.East, _town.North, _town.Farm };
            var share = new TerritoryShare(_town.Ledger, buildings.Count);
            var hill = new HillControl(new HillZone(Vector3.Zero, 5f), new HillSettings(0f, 0f, 5f));
            var scavenging = new ScavengingArea(new LootCache[0], new DropOff(new WorldPoint(0f, 0f), new Wallet()), 1f);
            var surroundings = new RivalSurroundings(new RivalMap(hill, scavenging, new FakeCoverFinder()), new RivalHouses(_town.Blue, _town.Red, buildings), _intel)
                .WithTerritory(new RivalTerritory(_town.Map, share, _clock));
            var unit = new FakeRivalUnit(_town.West1.Entrance);
            _world = new RivalWorld(new RivalSquad(new[] { unit }, _town.West1.Entrance), surroundings, _settings);
        }

        [Test]
        public void Value_BuildingThatCompletesAnOwnBlock_BeatsAnUnlinkedOne()
        {
            _town.Claim(_town.Red, _town.West1);

            Assert.Greater(BuildingValuation.ValueOf(_world, _town.West2), BuildingValuation.ValueOf(_world, _town.East));
        }

        [Test]
        public void Value_Landmark_AddsTheLandmarkValue()
        {
            float withLandmark = BuildingValuation.ValueOf(_world, _town.North);
            _settings.Territory.WithLandmarkValue(0f);

            Assert.AreEqual(RivalTerritorySettings.DefaultLandmarkValue, withLandmark - BuildingValuation.ValueOf(_world, _town.North), 1e-4f);
        }

        [Test]
        public void Value_Corner_AddsTheCornerValue()
        {
            float withCorner = BuildingValuation.ValueOf(_world, _town.Middle);
            _settings.Territory.WithValues(RivalTerritorySettings.DefaultBlockValue, RivalTerritorySettings.DefaultConnectionValue, 0f);

            Assert.AreEqual(RivalTerritorySettings.DefaultCornerValue, withCorner - BuildingValuation.ValueOf(_world, _town.Middle), 1e-4f);
        }

        [Test]
        public void Value_KnownMutantsAtTheDoor_LowerIt()
        {
            float calm = BuildingValuation.ValueOf(_world, _town.East);
            _mutants.Add(new FakeCombatTarget(_town.East.Entrance, 10f));
            _intel.Observe(0f, _town.Ledger.Houses);

            Assert.Less(BuildingValuation.ValueOf(_world, _town.East), calm);
            Assert.Less(RivalOdds.ConfidenceAt(_world, _town.East.Entrance), 1f);
        }

        [Test]
        public void TimerPlay_EarlyInTheMatch_ChangesNothing()
        {
            _town.Claim(_town.Blue, _town.East);

            Assert.AreEqual(1f, RivalTimerPlay.AttackFactor(_world));
            Assert.AreEqual(1f, RivalTimerPlay.DefenceFactor(_world));
        }

        [Test]
        public void TimerPlay_BehindAtTheEnd_AttacksHarder()
        {
            _town.Claim(_town.Blue, _town.East);
            _clock.Tick(MatchSeconds);

            Assert.AreEqual(1f + RivalTerritorySettings.DefaultBehindBoost, RivalTimerPlay.AttackFactor(_world), 1e-4f);
            Assert.AreEqual(1f, RivalTimerPlay.DefenceFactor(_world));
        }

        [Test]
        public void TimerPlay_AheadLate_DefendsHarder()
        {
            _town.Claim(_town.Red, _town.East);
            _clock.Tick(MatchSeconds);

            Assert.AreEqual(1f + RivalTerritorySettings.DefaultAheadBoost, RivalTimerPlay.DefenceFactor(_world), 1e-4f);
        }

        [Test]
        public void TrainingPlan_EnoughHouses_TrainsInARearHouseNotTheBase()
        {
            ClaimedHouse baseHouse = _town.Claim(_town.Red, _town.West1);
            _town.Claim(_town.Red, _town.West2);
            _town.Claim(_town.Red, _town.Farm);
            var progression = new SkillProgression(new ExperienceSettings(), SoldierSettings.DefaultMaxLevel);
            var grounds = new TrainingGrounds(new TrainingSettings(), progression, new FakeStationedSoldiers());
            var plan = new RivalTrainingPlan(grounds);

            plan.Update(_world);

            Assert.IsNotNull(plan.Current);
            Assert.AreNotSame(baseHouse, plan.Current);
            Assert.IsTrue(grounds.TryGetSkill(plan.Current, out _));
        }

        [Test]
        public void TerritorySettings_Invalid_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new RivalTerritorySettings().WithValues(-1f, 0f, 0f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new RivalTerritorySettings().WithTimerPlay(1.5f, 0f, 0f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new RivalTerritorySettings().WithTrainingMinHouses(0));
        }

        [Test]
        public void TrainingPlan_TooFewHouses_TrainsNowhere()
        {
            _town.Claim(_town.Red, _town.West1);
            var progression = new SkillProgression(new ExperienceSettings(), SoldierSettings.DefaultMaxLevel);
            var plan = new RivalTrainingPlan(new TrainingGrounds(new TrainingSettings(), progression, new FakeStationedSoldiers()));

            plan.Update(_world);

            Assert.IsNull(plan.Current);
        }
    }
}

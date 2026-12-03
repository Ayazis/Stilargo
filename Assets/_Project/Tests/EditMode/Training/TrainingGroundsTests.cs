using System;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Training;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Training
{
    public sealed class TrainingGroundsTests
    {
        private const int MaxTrainingLevel = 2;
        private const float SecondsToLevelOne = 20f;

        private ClaimedHouse _house;
        private FakeStationedSoldiers _stationed;
        private SkillProgression _progression;
        private TrainingGrounds _grounds;
        private Soldier _soldier;

        [SetUp]
        public void SetUp()
        {
            HouseClaim claim = FortificationTestHouse.CreateClaim(FortificationTestHouse.CreateDropOff());
            claim.TryClaim(FortificationTestHouse.CreateBuilding());
            _house = claim.House;
            _stationed = new FakeStationedSoldiers();
            _progression = new SkillProgression(new ExperienceSettings(), SoldierSettings.DefaultMaxLevel);
            var settings = new TrainingSettings().WithMaxTrainingLevel(MaxTrainingLevel).WithSlotBonusShareWhileTraining(0.5f);
            _grounds = new TrainingGrounds(settings, _progression, _stationed);
            _soldier = new Soldier("Trainee", Team.Blue, new SkillSet(SoldierSettings.DefaultMaxLevel));
            _stationed.Station(_soldier, _house.Building);
        }

        [Test]
        public void Tick_Training_StationedSoldierLevelsTheChosenSkill()
        {
            _grounds.Train(_house, Skill.Medical);

            TickSeconds(SecondsToLevelOne);

            Assert.AreEqual(1, _soldier.Skills.LevelOf(Skill.Medical));
            Assert.AreEqual(0, _soldier.Skills.LevelOf(Skill.Assault));
        }

        [Test]
        public void Tick_SmallSteps_AddUpToWholePoints()
        {
            _grounds.Train(_house, Skill.Recon);

            for (int frame = 0; frame < 10; frame++)
            {
                _grounds.Tick(0.25f);
            }

            Assert.AreEqual(2, _soldier.Skills.ExperienceOf(Skill.Recon));
        }

        [Test]
        public void Tick_StopsAtTheTrainingCap()
        {
            _grounds.Train(_house, Skill.Assault);

            TickSeconds(1000f);

            Assert.AreEqual(MaxTrainingLevel, _soldier.Skills.LevelOf(Skill.Assault));
            Assert.AreEqual(0, _soldier.Skills.ExperienceOf(Skill.Assault));
        }

        [Test]
        public void Tick_NotTraining_GivesNothing()
        {
            TickSeconds(SecondsToLevelOne);

            Assert.AreEqual(0, _soldier.Skills.ExperienceOf(Skill.Assault));
        }

        [Test]
        public void Tick_OtherTeamsSoldier_GainsNothing()
        {
            var stranger = new Soldier("Stranger", Team.Red, new SkillSet(SoldierSettings.DefaultMaxLevel));
            _stationed.Station(stranger, _house.Building);
            _grounds.Train(_house, Skill.Medical);

            TickSeconds(SecondsToLevelOne);

            Assert.AreEqual(0, stranger.Skills.LevelOf(Skill.Medical));
        }

        [Test]
        public void Stop_EndsTrainingAndRestoresTheSlotBonus()
        {
            _grounds.Train(_house, Skill.Medical);
            Assert.AreEqual(0.5f, _grounds.SlotBonusShareFor(_house.Building));

            _grounds.Stop(_house);

            Assert.IsFalse(_grounds.TryGetSkill(_house, out _));
            Assert.AreEqual(1f, _grounds.SlotBonusShareFor(_house.Building));
        }

        [Test]
        public void HouseFalls_TrainingEnds()
        {
            _grounds.Train(_house, Skill.Medical);

            _house.TakeDamage(_house.MaxHealth);
            TickSeconds(SecondsToLevelOne);

            Assert.IsFalse(_grounds.TryGetSkill(_house, out _));
            Assert.AreEqual(0, _soldier.Skills.ExperienceOf(Skill.Medical));
            Assert.AreEqual(1f, _grounds.SlotBonusShareFor(_house.Building));
        }

        [Test]
        public void Train_UnownedHouse_Throws()
        {
            _house.TakeDamage(_house.MaxHealth);

            Assert.Throws<InvalidOperationException>(() => _grounds.Train(_house, Skill.Medical));
        }

        [Test]
        public void Settings_Invalid_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrainingSettings().WithExperiencePerSecond(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrainingSettings().WithMaxTrainingLevel(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrainingSettings().WithSlotBonusShareWhileTraining(1.5f));
        }

        [Test]
        public void PositionBonus_Scaled_ShrinksRangeSightAndProtection()
        {
            var bonus = new PositionBonus(4f, 8f, new CombatProtection(0.5f, 0.6f));

            PositionBonus half = bonus.Scaled(0.5f);
            PositionBonus none = bonus.Scaled(0f);

            Assert.AreEqual(2f, half.RangeMetres, 1e-5f);
            Assert.AreEqual(4f, half.SightMetres, 1e-5f);
            Assert.AreEqual(0.75f, half.Protection.HitChanceMultiplier, 1e-5f);
            Assert.AreEqual(0.8f, half.Protection.DamageMultiplier, 1e-5f);
            Assert.AreEqual(1f, none.Protection.DamageMultiplier, 1e-5f);
            Assert.AreEqual(0f, none.RangeMetres, 1e-5f);
        }

        private void TickSeconds(float seconds)
        {
            _grounds.Tick(seconds);
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hud;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Training;
using Stilargo.Tests.EditMode.Fortification;
using Stilargo.Tests.EditMode.Training;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class TrainingMenuTests
    {
        private HouseClaim _claim;
        private TrainingMenu _menu;

        [SetUp]
        public void SetUp()
        {
            _claim = FortificationTestHouse.CreateClaim(FortificationTestHouse.CreateDropOff());
            GarrisonBuilding building = FortificationTestHouse.CreateBuilding();
            var target = new ClaimTarget(_claim, new ClaimCandidatePicker(new List<GarrisonBuilding> { building }));
            var progression = new SkillProgression(new ExperienceSettings(), SoldierSettings.DefaultMaxLevel);
            var grounds = new TrainingGrounds(new TrainingSettings(), progression, new FakeStationedSoldiers());
            _menu = new TrainingMenu(target, grounds);
            _claim.TryClaim(building);
        }

        [Test]
        public void Cycle_GoesThroughEverySkillThenOff()
        {
            Assert.AreEqual("Training: off", _menu.ButtonText);

            foreach (Skill skill in SkillSet.All)
            {
                _menu.Cycle();
                Assert.AreEqual($"Training: {skill}", _menu.ButtonText);
            }

            _menu.Cycle();
            Assert.AreEqual("Training: off", _menu.ButtonText);
        }

        [Test]
        public void NoHouse_CycleDoesNothing()
        {
            _claim.House.TakeDamage(_claim.House.MaxHealth);

            _menu.Cycle();

            Assert.IsFalse(_menu.HasHouse);
            Assert.AreEqual("Training: off", _menu.ButtonText);
        }
    }
}

using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class SoldierEnlistmentTests
    {
        [Test]
        public void Enlist_PicksNameAndLevelsFromRandomAndAddsToRoster()
        {
            var settings = new SoldierSettings().WithNamePool(new[] { "Abel", "Bruno" }).WithStartingLevels(1, 3);

            // First roll picks the name; then one roll per skill in SkillSet.All order.
            var random = new FakeRandomSource(0f, 0.6f, 0f, 0.99f, 0.5f, 0.4f, 0.7f);
            var enlistment = new SoldierEnlistment(settings, random);
            var roster = new Roster(Team.Red);

            Soldier soldier = enlistment.Enlist(roster);

            Assert.AreEqual("Bruno", soldier.Name);
            Assert.AreEqual(Team.Red, soldier.Team);
            Assert.AreEqual(1, soldier.Skills.LevelOf(Skill.Assault));
            Assert.AreEqual(3, soldier.Skills.LevelOf(Skill.Marksmanship));
            Assert.AreEqual(2, soldier.Skills.LevelOf(Skill.Medical));
            Assert.AreEqual(2, soldier.Skills.LevelOf(Skill.Recon));
            Assert.AreEqual(3, soldier.Skills.LevelOf(Skill.Engineering));
            CollectionAssert.AreEqual(new[] { soldier }, roster.Soldiers);
        }
    }
}

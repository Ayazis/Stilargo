using System;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Soldiers
{
    public sealed class RosterTests
    {
        private const int MaxLevel = 10;

        [Test]
        public void Add_SameTeam_KeepsSoldierAndRaisesAdded()
        {
            var roster = new Roster(Team.Blue);
            Soldier added = null;
            roster.Added += soldier => added = soldier;
            Soldier abel = SoldierOf(Team.Blue);

            roster.Add(abel);

            Assert.AreSame(abel, added);
            CollectionAssert.AreEqual(new[] { abel }, roster.Soldiers);
        }

        [Test]
        public void Add_OtherTeam_Throws()
        {
            var roster = new Roster(Team.Blue);

            Assert.Throws<ArgumentException>(() => roster.Add(SoldierOf(Team.Red)));
        }

        [Test]
        public void Add_Twice_Throws()
        {
            var roster = new Roster(Team.Red);
            Soldier soldier = SoldierOf(Team.Red);
            roster.Add(soldier);

            Assert.Throws<ArgumentException>(() => roster.Add(soldier));
        }

        [Test]
        public void Add_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new Roster(Team.Blue).Add(null));
        }

        private static Soldier SoldierOf(Team team)
        {
            return new Soldier("Abel", team, new SkillSet(MaxLevel));
        }
    }
}

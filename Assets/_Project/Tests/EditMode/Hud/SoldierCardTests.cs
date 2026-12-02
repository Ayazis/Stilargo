using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hud;
using Stilargo.Core.Injuries;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;
using Stilargo.Tests.EditMode.Selection;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class SoldierCardTests
    {
        private Dictionary<ISelectable, Soldier> _soldierByUnit;
        private UnitSelection _selection;
        private SoldierCard _card;
        private FakeSelectable _first;
        private FakeSelectable _second;
        private Soldier _abel;

        [SetUp]
        public void SetUp()
        {
            _first = new FakeSelectable();
            _second = new FakeSelectable();
            _abel = new Soldier("Abel", Team.Blue, new SkillSet(SoldierSettings.DefaultMaxLevel));
            _soldierByUnit = new Dictionary<ISelectable, Soldier>
            {
                { _first, _abel },
                { _second, new Soldier("Bruno", Team.Blue, new SkillSet(SoldierSettings.DefaultMaxLevel)) },
            };
            _selection = new UnitSelection();
            _card = new SoldierCard(_selection, _soldierByUnit, new Dictionary<ISelectable, SoldierVitals>());
        }

        [Test]
        public void Shown_NothingSelected_IsNull()
        {
            Assert.IsNull(_card.Shown);
        }

        [Test]
        public void Shown_OneSelected_IsThatSoldier()
        {
            _selection.Replace(new ISelectable[] { _first });

            Assert.AreSame(_abel, _card.Shown);
        }

        [Test]
        public void Shown_TwoSelected_IsNull()
        {
            _selection.Replace(new ISelectable[] { _first, _second });

            Assert.IsNull(_card.Shown);
        }

        [Test]
        public void Shown_UnknownUnit_IsNull()
        {
            _selection.Replace(new ISelectable[] { new FakeSelectable() });

            Assert.IsNull(_card.Shown);
        }

        [Test]
        public void SoldierSkills_ListsEverySkillWithLevelAndMax()
        {
            _abel.Skills.SetLevel(Skill.Recon, 2);

            string text = HudText.SoldierSkills(_abel.Skills);

            StringAssert.Contains("Recon: 2 / 10", text);
            StringAssert.Contains("Assault: 0 / 10", text);
            Assert.AreEqual(SkillSet.All.Count, text.Split('\n').Length);
        }
    }
}

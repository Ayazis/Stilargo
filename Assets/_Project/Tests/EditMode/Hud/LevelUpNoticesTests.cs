using NUnit.Framework;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hud;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class LevelUpNoticesTests
    {
        private const float NoticeSeconds = 2f;
        private const int MaxShown = 2;
        private const int OneLevel = 20;

        private SkillProgression _progression;
        private LevelUpNotices _notices;

        [SetUp]
        public void SetUp()
        {
            ExperienceSettings settings = new ExperienceSettings().WithLevelUpNotices(NoticeSeconds, MaxShown);
            _progression = new SkillProgression(settings, SoldierSettings.DefaultMaxLevel);
            _notices = new LevelUpNotices(_progression, Team.Blue, settings);
        }

        [Test]
        public void LevelUp_OwnTeam_AddsLine()
        {
            _progression.Award(Soldier("Abel", Team.Blue), Skill.Marksmanship, OneLevel);

            CollectionAssert.AreEqual(new[] { "Abel: Marksmanship 1" }, _notices.Lines);
        }

        [Test]
        public void LevelUp_OtherTeam_IsIgnored()
        {
            _progression.Award(Soldier("Bruno", Team.Red), Skill.Recon, OneLevel);

            Assert.IsEmpty(_notices.Lines);
        }

        [Test]
        public void Tick_PastNoticeTime_RemovesLine()
        {
            _progression.Award(Soldier("Abel", Team.Blue), Skill.Recon, OneLevel);
            int revision = _notices.Revision;

            _notices.Tick(NoticeSeconds);

            Assert.IsEmpty(_notices.Lines);
            Assert.AreNotEqual(revision, _notices.Revision);
        }

        [Test]
        public void Tick_BeforeNoticeTime_KeepsLine()
        {
            _progression.Award(Soldier("Abel", Team.Blue), Skill.Recon, OneLevel);

            _notices.Tick(NoticeSeconds / 2f);

            Assert.AreEqual(1, _notices.Lines.Count);
        }

        [Test]
        public void TooManyLevelUps_DropTheOldest()
        {
            Soldier abel = Soldier("Abel", Team.Blue);

            _progression.Award(abel, Skill.Assault, OneLevel);
            _progression.Award(abel, Skill.Recon, OneLevel);
            _progression.Award(abel, Skill.Medical, OneLevel);

            CollectionAssert.AreEqual(new[] { "Abel: Recon 1", "Abel: Medical 1" }, _notices.Lines);
        }

        private static Soldier Soldier(string name, Team team)
        {
            return new Soldier(name, team, new SkillSet(SoldierSettings.DefaultMaxLevel));
        }
    }
}

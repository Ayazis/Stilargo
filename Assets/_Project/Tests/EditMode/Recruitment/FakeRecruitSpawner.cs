using Stilargo.Core.Fortification;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Recruitment
{
    /// <summary>Counts spawns; each spawn adds one living unit and returns a fresh soldier.</summary>
    public sealed class FakeRecruitSpawner : IRecruitSpawner
    {
        private const string SoldierName = "Recruit";

        public int LivingUnits { get; set; }

        public int Spawned { get; private set; }

        public Soldier LastSoldier { get; private set; }

        public Soldier Spawn()
        {
            Spawned++;
            LivingUnits++;
            LastSoldier = new Soldier(SoldierName, Team.Blue, new SkillSet(SoldierSettings.DefaultMaxLevel));
            return LastSoldier;
        }
    }
}

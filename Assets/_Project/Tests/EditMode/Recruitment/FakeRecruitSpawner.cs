using Stilargo.Core.Recruitment;

namespace Stilargo.Tests.EditMode.Recruitment
{
    /// <summary>Counts spawns; each spawn adds one living unit.</summary>
    public sealed class FakeRecruitSpawner : IRecruitSpawner
    {
        public int LivingUnits { get; set; }

        public int Spawned { get; private set; }

        public void Spawn()
        {
            Spawned++;
            LivingUnits++;
        }
    }
}

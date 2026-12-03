using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Recruitment
{
    /// <summary>Puts a new soldier on the map for one side and counts that side's living soldiers.</summary>
    public interface IRecruitSpawner
    {
        int LivingUnits { get; }

        /// <summary>Spawns a soldier and returns them, so the barracks can set their starting skills.</summary>
        Soldier Spawn();
    }
}

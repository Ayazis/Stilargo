namespace Stilargo.Core.Recruitment
{
    /// <summary>Puts a new soldier on the map for one side and counts that side's living soldiers.</summary>
    public interface IRecruitSpawner
    {
        int LivingUnits { get; }

        void Spawn();
    }
}

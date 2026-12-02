using Stilargo.Core.Garrison;

namespace Stilargo.Core.Rival
{
    /// <summary>Which building a <see cref="TakeHouseStrategy"/> walks to and claims, and how much the rival wants it.</summary>
    public interface IRivalHouseChoice
    {
        /// <summary>The building to take now; false when there is none worth taking.</summary>
        bool TryChoose(RivalWorld world, out GarrisonBuilding building);

        /// <summary>How much the rival wants to take <paramref name="building"/>, before the odds of the fight there.</summary>
        float Desire(RivalWorld world, GarrisonBuilding building);
    }
}

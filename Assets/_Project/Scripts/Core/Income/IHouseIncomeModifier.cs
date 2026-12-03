using Stilargo.Core.Fortification;

namespace Stilargo.Core.Income
{
    /// <summary>Scales what a house earns for reasons outside the house itself, such as where it lies.</summary>
    public interface IHouseIncomeModifier
    {
        /// <summary>1 leaves the income as it is.</summary>
        float IncomeMultiplierFor(ClaimedHouse house);
    }
}

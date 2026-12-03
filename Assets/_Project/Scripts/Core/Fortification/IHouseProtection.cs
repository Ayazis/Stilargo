using Stilargo.Core.Combat;

namespace Stilargo.Core.Fortification
{
    /// <summary>Protection a house gets from outside itself, such as standing in a fully owned block.</summary>
    public interface IHouseProtection
    {
        CombatProtection ProtectionFor(ClaimedHouse house);
    }
}

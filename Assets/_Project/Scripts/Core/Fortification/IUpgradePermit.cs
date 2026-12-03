namespace Stilargo.Core.Fortification
{
    /// <summary>Decides whether a house may get new fortifications at all.</summary>
    public interface IUpgradePermit
    {
        bool CanUpgrade(ClaimedHouse house);
    }
}

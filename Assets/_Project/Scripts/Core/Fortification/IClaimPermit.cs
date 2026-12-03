using Stilargo.Core.Garrison;

namespace Stilargo.Core.Fortification
{
    /// <summary>A rule a building must pass before a team may claim it, on top of it being free to take.</summary>
    public interface IClaimPermit
    {
        bool AllowsClaim(GarrisonBuilding building, Team team);
    }
}

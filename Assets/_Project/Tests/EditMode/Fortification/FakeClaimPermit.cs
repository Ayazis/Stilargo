using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Tests.EditMode.Fortification
{
    /// <summary>Allows every claim or none, as the test sets it.</summary>
    public sealed class FakeClaimPermit : IClaimPermit
    {
        public bool IsAllowed { get; set; }

        public bool AllowsClaim(GarrisonBuilding building, Team team)
        {
            return IsAllowed;
        }
    }
}

using Stilargo.Core.Capture;
using Stilargo.Core.Fortification;

namespace Stilargo.Tests.EditMode.Capture
{
    /// <summary>Reads the team of <see cref="FakeOccupant"/>s.</summary>
    public sealed class FakeOccupantTeams : IOccupantTeams
    {
        public bool IsOnTeam(object occupant, Team team)
        {
            return occupant is FakeOccupant fake && fake.Team == team;
        }
    }
}

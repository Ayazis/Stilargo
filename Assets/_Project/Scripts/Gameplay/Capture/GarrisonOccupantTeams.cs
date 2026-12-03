using Stilargo.Core.Capture;
using Stilargo.Core.Fortification;
using Stilargo.Gameplay.Garrison;

namespace Stilargo.Gameplay.Capture
{
    /// <summary>Reads an occupant's team from its garrison component, which knows the soldier it carries.</summary>
    public sealed class GarrisonOccupantTeams : IOccupantTeams
    {
        public bool IsOnTeam(object occupant, Team team)
        {
            GarrisonOccupant garrisonOccupant = occupant as GarrisonOccupant;
            return garrisonOccupant != null && garrisonOccupant.IsOnTeam(team);
        }
    }
}

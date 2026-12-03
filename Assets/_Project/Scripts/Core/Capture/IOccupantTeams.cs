using Stilargo.Core.Fortification;

namespace Stilargo.Core.Capture
{
    /// <summary>Tells which team a garrison slot's occupant fights for.</summary>
    public interface IOccupantTeams
    {
        bool IsOnTeam(object occupant, Team team);
    }
}

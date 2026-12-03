using Stilargo.Core.Fortification;

namespace Stilargo.Tests.EditMode.Capture
{
    /// <summary>A garrison occupant that only knows its team.</summary>
    public sealed class FakeOccupant
    {
        public FakeOccupant(Team team)
        {
            Team = team;
        }

        public Team Team { get; }
    }
}

using Stilargo.Core.Fortification;

namespace Stilargo.Core.Intel
{
    /// <summary>Who owned a building when a team last looked: a team or nobody, and whether it was standing.</summary>
    public readonly struct KnownOwner
    {
        public KnownOwner(Team? owner, bool isStanding)
        {
            Owner = owner;
            IsStanding = isStanding;
        }

        public static KnownOwner Unoccupied => new KnownOwner(null, true);

        public Team? Owner { get; }

        public bool IsStanding { get; }

        public bool IsOwnedBy(Team team)
        {
            return IsStanding && Owner == team;
        }
    }
}

namespace Stilargo.Core.Capture
{
    /// <summary>What one team knows about, and holds of, a building.</summary>
    public enum BuildingStatus
    {
        /// <summary>The team has never seen it.</summary>
        Unknown,

        /// <summary>Seen, or partly searched, but the team has nobody inside and does not own it.</summary>
        Explored,

        /// <summary>The team's units are inside, searching or holding it, but it is not claimed yet.</summary>
        Occupied,

        /// <summary>The team owns it.</summary>
        Claimed,
    }
}

namespace Stilargo.Core.City.Growth
{
    /// <summary>What one small square of a house's side is.</summary>
    public enum WallCell : byte
    {
        /// <summary>No wall: above the eaves, beside the house, or set far back.</summary>
        None,
        Wall,

        /// <summary>A window, its shutters or a door; nothing may cover it.</summary>
        Opening
    }
}

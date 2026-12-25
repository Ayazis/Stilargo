namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>Where in a room a prop belongs.</summary>
    public enum PropPlace
    {
        /// <summary>With its back against any wall.</summary>
        Wall,

        /// <summary>Against the wall, centred under a window.</summary>
        UnderWindow,

        /// <summary>In a corner of the room.</summary>
        Corner,

        /// <summary>Out on the floor, clear of the walls.</summary>
        Floor
    }
}

namespace Stilargo.Core.Rendering
{
    /// <summary>How a photo tour shows the start house, whoever stands in it.</summary>
    public enum StartHouseView
    {
        /// <summary>As in a match: open while a soldier is inside.</summary>
        AsPlayed,

        /// <summary>Whole, with its roof on.</summary>
        Closed,

        /// <summary>Opened up on the ground floor.</summary>
        Ground,

        /// <summary>Opened up on the upper floor.</summary>
        Upper
    }
}

namespace Stilargo.Core.City.Remains
{
    /// <summary>Where a group of remains lies in the town.</summary>
    public enum RemainsPlace
    {
        /// <summary>At the foot of a house's walls on the street, facing it and clear of the front door.</summary>
        HouseFront,

        /// <summary>At the side of a street, lined up with it, as cars were left.</summary>
        StreetSide,

        /// <summary>Anywhere on gardens, yards, squares, meadows and fields.</summary>
        OpenGround,

        /// <summary>In the canal, along its banks.</summary>
        CanalBank,

        /// <summary>On the street along the canal's edge, lined up with it.</summary>
        Quayside,

        /// <summary>On the ridge of a house, lined up with it.</summary>
        Roof,

        /// <summary>On a chimney.</summary>
        Chimney
    }
}

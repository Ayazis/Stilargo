using System;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>One house to hang doors in: its layout, and where each doorway is in the world.</summary>
    public sealed class DoorSite
    {
        public DoorSite(InteriorLayout layout, Func<WallPiece, int, DoorSpot> spotOf)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            SpotOf = spotOf ?? throw new ArgumentNullException(nameof(spotOf));
        }

        public InteriorLayout Layout { get; }

        /// <summary>The place of a doorway on a floor.</summary>
        public Func<WallPiece, int, DoorSpot> SpotOf { get; }
    }
}

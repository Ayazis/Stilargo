using System;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>One room of a laid-out floor: the cells it covers and what kind of room it is.</summary>
    public sealed class LayoutRoom
    {
        public LayoutRoom(GridRect area, RoomKind kind)
        {
            Area = area;
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
        }

        public GridRect Area { get; }

        public RoomKind Kind { get; }
    }
}

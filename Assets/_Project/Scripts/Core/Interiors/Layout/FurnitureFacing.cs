using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Which way a piece's front looks: across its long side, away from the wall it stands against.</summary>
    public static class FurnitureFacing
    {
        public static Facing Of(GridRect area, GridRect room, GridPosition approach)
        {
            if (area.Width > area.Height)
            {
                return area.Min.Y == room.Min.Y ? Facing.North : Facing.South;
            }

            if (area.Height > area.Width)
            {
                return area.Min.X == room.Min.X ? Facing.East : Facing.West;
            }

            return Towards(area, approach);
        }

        // A square piece has no long side, so it faces whoever can reach it.
        private static Facing Towards(GridRect area, GridPosition approach)
        {
            if (approach.Y >= area.YMax)
            {
                return Facing.North;
            }

            if (approach.Y < area.Min.Y)
            {
                return Facing.South;
            }

            return approach.X >= area.XMax ? Facing.East : Facing.West;
        }
    }
}

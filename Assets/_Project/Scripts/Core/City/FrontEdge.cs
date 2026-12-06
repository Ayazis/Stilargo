namespace Stilargo.Core.City
{
    /// <summary>The street-side edge of a plot in metres: its centre, length, and the yaw facing out to the street.</summary>
    internal readonly struct FrontEdge
    {
        private const float Half = 0.5f;

        private FrontEdge(float centreX, float centreZ, float lengthMetres, Facing facing)
        {
            CentreX = centreX;
            CentreZ = centreZ;
            LengthMetres = lengthMetres;
            Facing = facing;
        }

        public float CentreX { get; }

        public float CentreZ { get; }

        public float LengthMetres { get; }

        public Facing Facing { get; }

        public float YawDegrees => StreetDetailPlanner.YawOf(Facing);

        public static FrontEdge Of(Plot plot, float cellSize)
        {
            GridRect area = plot.Area;
            float west = area.Min.X * cellSize;
            float east = area.XMax * cellSize;
            float south = area.Min.Y * cellSize;
            float north = area.YMax * cellSize;
            float midX = (west + east) * Half;
            float midZ = (south + north) * Half;
            switch (plot.Front)
            {
                case Facing.North:
                    return new FrontEdge(midX, north, east - west, Facing.North);
                case Facing.East:
                    return new FrontEdge(east, midZ, north - south, Facing.East);
                case Facing.West:
                    return new FrontEdge(west, midZ, north - south, Facing.West);
                default:
                    return new FrontEdge(midX, south, east - west, Facing.South);
            }
        }

        /// <summary>A point <paramref name="along"/> the edge (from its centre, east/north positive) and <paramref name="out"/> towards the street.</summary>
        public (float X, float Z) PointOut(float along, float @out)
        {
            switch (Facing)
            {
                case Facing.North:
                    return (CentreX + along, CentreZ + @out);
                case Facing.East:
                    return (CentreX + @out, CentreZ + along);
                case Facing.West:
                    return (CentreX - @out, CentreZ + along);
                default:
                    return (CentreX + along, CentreZ - @out);
            }
        }
    }
}

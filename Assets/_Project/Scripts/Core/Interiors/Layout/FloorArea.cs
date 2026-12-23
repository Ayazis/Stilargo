using System;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>A rectangle of floor in layout cells that needn't start or end on a whole cell.</summary>
    public readonly struct FloorArea
    {
        private const float Half = 0.5f;

        public FloorArea((float West, float South) min, (float East, float North) max)
        {
            West = min.West;
            South = min.South;
            East = max.East;
            North = max.North;
        }

        public float West { get; }

        public float South { get; }

        public float East { get; }

        public float North { get; }

        public float MiddleEast => (West + East) * Half;

        public float MiddleNorth => (South + North) * Half;

        /// <summary>True when the point is in the area, or closer to it than <paramref name="margin"/>.</summary>
        public bool Holds(float east, float north, float margin = 0f)
        {
            return east >= West - margin && east <= East + margin && north >= South - margin && north <= North + margin;
        }

        /// <summary>This area with <paramref name="margin"/> taken off every side, but never narrower than <paramref name="least"/>
        /// unless it already was.</summary>
        public FloorArea ShrunkBy(float margin, float least)
        {
            float east = Math.Min(margin, Math.Max(0f, (East - West - least) * Half));
            float north = Math.Min(margin, Math.Max(0f, (North - South - least) * Half));
            return new FloorArea((West + east, South + north), (East - east, North - north));
        }

        public bool Overlaps(GridRect cells)
        {
            return West < cells.XMax && East > cells.Min.X && South < cells.YMax && North > cells.Min.Y;
        }

        /// <summary>True when the line runs through the area, or closer to it than <paramref name="margin"/>.</summary>
        public bool IsCrossedBy(WallLine line, float margin)
        {
            return West - margin < line.End.X && East + margin > line.Start.X && South - margin < line.End.Y && North + margin > line.Start.Y;
        }
    }
}

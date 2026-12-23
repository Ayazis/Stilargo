using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// The part of the house whose roof has fallen in, seen from above: an outline in shares of the house's width and
    /// depth, from its south-west corner (0, 0) to its north-east corner (1, 1).
    /// </summary>
    public sealed class RoofOpening
    {
        public static readonly RoofOpening None = new RoofOpening();

        private const int FewestCorners = 3;
        private const float Half = 0.5f;

        private readonly IReadOnlyList<(float East, float North)> _outline;

        public RoofOpening(IReadOnlyList<(float East, float North)> outline)
        {
            if (outline == null || outline.Count < FewestCorners)
            {
                throw new ArgumentException($"An opening has at least {FewestCorners} corners.", nameof(outline));
            }

            _outline = outline.ToList();
        }

        private RoofOpening()
        {
            _outline = Array.Empty<(float, float)>();
        }

        /// <summary>True when the middle of the wall cell at <paramref name="line"/>'s start has only sky above it.</summary>
        public bool IsOver(GridRect house, WallLine line)
        {
            bool isAlongX = line.Axis == WallAxis.AlongX;
            float east = (line.Start.X - house.Min.X + (isAlongX ? Half : 0f)) / house.Width;
            float north = (line.Start.Y - house.Min.Y + (isAlongX ? 0f : Half)) / house.Height;
            return Contains(east, north);
        }

        /// <summary>Counts the outline's edges east of the point: inside when their number is odd.</summary>
        public bool Contains(float east, float north)
        {
            bool isInside = false;
            for (int index = 0; index < _outline.Count; index++)
            {
                (float East, float North) from = _outline[index];
                (float East, float North) to = _outline[(index + 1) % _outline.Count];
                bool isCrossed = (from.North > north) != (to.North > north);
                if (isCrossed && east < from.East + ((north - from.North) * (to.East - from.East) / (to.North - from.North)))
                {
                    isInside = !isInside;
                }
            }

            return isInside;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// A photo tour's stand-ins for a district of ruins before every house has one: the showcase house's model also
    /// stands on the <see cref="Count"/> buildings nearest one building (an index into
    /// <see cref="BuildingShot.BuildingsOf"/>, that building included), so a tour can measure what many copies cost in
    /// one view. A review setting only; the normal game has <see cref="None"/>.
    /// </summary>
    public sealed class ShowcaseCopies
    {
        private const float Half = 0.5f;

        private ShowcaseCopies()
        {
        }

        public ShowcaseCopies(int count, int aroundBuildingIndex)
        {
            if (count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Must be positive; use None for no copies.");
            }

            if (aroundBuildingIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(aroundBuildingIndex), aroundBuildingIndex, "Must not be negative.");
            }

            Count = count;
            AroundBuildingIndex = aroundBuildingIndex;
        }

        /// <summary>No copies: every building keeps its own model.</summary>
        public static ShowcaseCopies None { get; } = new ShowcaseCopies();

        public int Count { get; }

        public int AroundBuildingIndex { get; }

        public bool AreRequested => Count > 0;

        /// <summary>The building plots that get a copy: the nearest first, ties in layout order; none for <see cref="None"/>.</summary>
        public IReadOnlyList<Plot> PlotsIn(CityLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            if (!AreRequested)
            {
                return Array.Empty<Plot>();
            }

            IReadOnlyList<Plot> buildings = BuildingShot.BuildingsOf(layout);
            if (AroundBuildingIndex >= buildings.Count)
            {
                throw new InvalidOperationException($"Showcase copies: building {AroundBuildingIndex} doesn't exist; the town has {buildings.Count}.");
            }

            (float x, float y) centre = CentreOf(buildings[AroundBuildingIndex]);
            return buildings
                .Select((plot, index) => (plot, index))
                .OrderBy(entry => SquaredDistance(CentreOf(entry.plot), centre))
                .ThenBy(entry => entry.index)
                .Take(Count)
                .Select(entry => entry.plot)
                .ToList();
        }

        private static (float x, float y) CentreOf(Plot plot)
        {
            GridRect area = plot.Area;
            return (area.Min.X + (area.Width * Half), area.Min.Y + (area.Height * Half));
        }

        private static float SquaredDistance((float x, float y) a, (float x, float y) b)
        {
            float dx = a.x - b.x;
            float dy = a.y - b.y;
            return (dx * dx) + (dy * dy);
        }
    }
}

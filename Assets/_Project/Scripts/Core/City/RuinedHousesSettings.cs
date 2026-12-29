using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Where the houses stand as ruins, loaded from <c>RuinedHouses.json</c>. A house in one of the areas becomes one when
    /// there is a ruin that fits its plot (<see cref="RuinKind"/>); the others stay whole.
    /// </summary>
    public sealed class RuinedHousesSettings
    {
        private const float Half = 0.5f;

        private readonly bool _isEnabled;
        private readonly IReadOnlyList<GroundRect> _areas;

        public RuinedHousesSettings(bool isEnabled, IEnumerable<GroundRect> areas)
        {
            _isEnabled = isEnabled;
            _areas = (areas ?? throw new ArgumentNullException(nameof(areas))).ToList();
        }

        public static RuinedHousesSettings Off { get; } = new RuinedHousesSettings(false, Array.Empty<GroundRect>());

        /// <summary>Whether the middle of the plot lies in one of the areas.</summary>
        public bool Covers(Plot plot, float cellSizeMetres)
        {
            if (plot == null)
            {
                throw new ArgumentNullException(nameof(plot));
            }

            float centreX = (plot.Area.Min.X + (plot.Area.Width * Half)) * cellSizeMetres;
            float centreZ = (plot.Area.Min.Y + (plot.Area.Height * Half)) * cellSizeMetres;
            return _isEnabled && _areas.Any(area => area.Contains(centreX, centreZ));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.City
{
    /// <summary>The chimney pot tops of every placed building, looked up by the building's plot centre (metres, Y up).</summary>
    public sealed class ChimneyIndex
    {
        private const float PlotCentreToleranceMetres = 1f;

        private readonly List<(Vector2 PlotCentre, Vector3 Top)> _tops = new List<(Vector2, Vector3)>();

        public void Add(Vector3 plotCentre, IEnumerable<Vector3> tops)
        {
            if (tops == null)
            {
                throw new ArgumentNullException(nameof(tops));
            }

            var centre = new Vector2(plotCentre.X, plotCentre.Z);
            foreach (Vector3 top in tops)
            {
                _tops.Add((centre, top));
            }
        }

        /// <summary>The first chimney of the building on the plot centred at (x, z); false when it has none.</summary>
        public bool TryTopAt(float x, float z, out Vector3 top)
        {
            var centre = new Vector2(x, z);
            foreach ((Vector2 plotCentre, Vector3 candidate) in _tops)
            {
                if (Vector2.Distance(plotCentre, centre) <= PlotCentreToleranceMetres)
                {
                    top = candidate;
                    return true;
                }
            }

            top = Vector3.Zero;
            return false;
        }
    }
}

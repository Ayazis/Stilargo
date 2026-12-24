using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>A spot a photo tour keeps explored, so its shots can show the border of the fog of war where no soldier stands.</summary>
    public sealed class TourVisionPoint
    {
        public TourVisionPoint(float eastMetres, float northMetres, float radiusMetres)
        {
            if (!(radiusMetres > 0f) || float.IsInfinity(radiusMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(radiusMetres), radiusMetres, "Must be a positive number.");
            }

            EastMetres = eastMetres;
            NorthMetres = northMetres;
            RadiusMetres = radiusMetres;
        }

        public float EastMetres { get; }

        public float NorthMetres { get; }

        public float RadiusMetres { get; }
    }
}

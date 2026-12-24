using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>Where the first soldier stands for a photo tour, and whether they already hold the flashlight.</summary>
    public sealed class TourSoldier
    {
        public TourSoldier(float eastMetres, float northMetres, int floor, float headingDegrees)
        {
            EastMetres = RequireFinite(eastMetres, nameof(eastMetres));
            NorthMetres = RequireFinite(northMetres, nameof(northMetres));
            Floor = floor >= 0 ? floor : throw new ArgumentOutOfRangeException(nameof(floor), floor, "Must not be negative.");
            HeadingDegrees = RequireFinite(headingDegrees, nameof(headingDegrees));
        }

        public float EastMetres { get; }

        public float NorthMetres { get; }

        /// <summary>The storey they stand on in the start house; 0 is the ground floor.</summary>
        public int Floor { get; }

        /// <summary>Where they look: 0 is north, 90 east.</summary>
        public float HeadingDegrees { get; }

        public bool HasFlashlight { get; private set; }

        public TourSoldier WithFlashlight(bool hasFlashlight)
        {
            HasFlashlight = hasFlashlight;
            return this;
        }

        public TourGear Gear { get; private set; }

        public TourSoldier WithGear(TourGear gear)
        {
            Gear = gear;
            return this;
        }

        private static float RequireFinite(float value, string name)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? throw new ArgumentOutOfRangeException(name, value, "Must be finite.") : value;
        }
    }
}

using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// How much position-based wear the buildings get, loaded from <c>BuildingWear.json</c>: moss patches on the
    /// roofs.
    /// </summary>
    public sealed class BuildingWearSettings
    {
        public const int DefaultMaxRoofMossPatches = 3;
        public const float DefaultMinRoofMossMetres = 1.5f;
        public const float DefaultMaxRoofMossMetres = 4f;

        public bool IsEnabled { get; private set; } = true;

        /// <summary>Each roof gets between none and this many moss patches.</summary>
        public int MaxRoofMossPatches { get; private set; } = DefaultMaxRoofMossPatches;

        public float MinRoofMossMetres { get; private set; } = DefaultMinRoofMossMetres;

        public float MaxRoofMossMetres { get; private set; } = DefaultMaxRoofMossMetres;

        public BuildingWearSettings Disabled()
        {
            IsEnabled = false;
            return this;
        }

        public BuildingWearSettings WithRoofMoss(int maxPatches, float minMetres, float maxMetres)
        {
            if (maxPatches < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPatches), maxPatches, "Must not be negative.");
            }

            if (!(minMetres > 0f) || !(maxMetres >= minMetres) || float.IsInfinity(maxMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(maxMetres), maxMetres, "Sizes must be positive with max at least min.");
            }

            MaxRoofMossPatches = maxPatches;
            MinRoofMossMetres = minMetres;
            MaxRoofMossMetres = maxMetres;
            return this;
        }
    }
}

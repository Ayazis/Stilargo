using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.City.CanalTown;

namespace Stilargo.Gameplay.City
{
    /// <summary>What <see cref="CitySpawner"/> builds: the planned layout, its street furniture and the canal town it came from.</summary>
    public sealed class CityPlan
    {
        public CityPlan(CityLayout layout, IReadOnlyList<StreetProp> streetProps, CanalTown town)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            StreetProps = streetProps ?? throw new ArgumentNullException(nameof(streetProps));
            Town = town ?? throw new ArgumentNullException(nameof(town));
        }

        public CityLayout Layout { get; }

        public IReadOnlyList<StreetProp> StreetProps { get; }

        /// <summary>The town whose canal and entries the city also draws.</summary>
        public CanalTown Town { get; }

        /// <summary>How densely parks and gardens are planted; the defaults until <see cref="WithVegetation"/>.</summary>
        public VegetationSettings Vegetation { get; private set; } = new VegetationSettings();

        public CityPlan WithVegetation(VegetationSettings vegetation)
        {
            Vegetation = vegetation ?? throw new ArgumentNullException(nameof(vegetation));
            return this;
        }
    }
}

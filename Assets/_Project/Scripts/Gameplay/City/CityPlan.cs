using System;
using Stilargo.Core.Scenarios;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.City.Ground;
using Stilargo.Gameplay.Interiors;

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

        /// <summary>What stands on the open ground; the defaults until <see cref="WithOpenGround"/>.</summary>
        public OpenGroundSettings OpenGround { get; private set; } = new OpenGroundSettings();

        public CityPlan WithOpenGround(OpenGroundSettings openGround)
        {
            OpenGround = openGround ?? throw new ArgumentNullException(nameof(openGround));
            return this;
        }

        /// <summary>How the ground is worn; the defaults until <see cref="WithGroundWear"/>.</summary>
        public GroundWearSettings GroundWear { get; private set; } = new GroundWearSettings();

        /// <summary>Varies the ground from town to town.</summary>
        public int GroundSeed { get; private set; }

        public CityPlan WithGroundWear(GroundWearSettings groundWear, int seed)
        {
            GroundWear = groundWear ?? throw new ArgumentNullException(nameof(groundWear));
            GroundSeed = seed;
            return this;
        }

        /// <summary>The isolated start house to build, or null for none (until <see cref="WithStartHouse"/>).</summary>
        public StartHouseBlueprint StartHouse { get; private set; }

        /// <summary>How the ruins' ivy is shown; the defaults until <see cref="WithIvy"/>.</summary>
        public IvySettings Ivy { get; private set; } = new IvySettings();

        public CityPlan WithIvy(IvySettings ivy)
        {
            Ivy = ivy ?? throw new ArgumentNullException(nameof(ivy));
            return this;
        }

        /// <summary>Where the houses stand as ruins; nowhere until <see cref="WithRuinedHouses"/>.</summary>
        public RuinedHousesSettings RuinedHouses { get; private set; } = RuinedHousesSettings.Off;

        public CityPlan WithRuinedHouses(RuinedHousesSettings ruinedHouses)
        {
            RuinedHouses = ruinedHouses ?? throw new ArgumentNullException(nameof(ruinedHouses));
            return this;
        }

        public CityPlan WithStartHouse(StartHouseBlueprint startHouse)
        {
            StartHouse = startHouse ?? throw new ArgumentNullException(nameof(startHouse));
            return this;
        }

        /// <summary>The scenario's second walkable house, or null for none (until <see cref="WithPharmacy"/>).</summary>
        public StartHouseBlueprint Pharmacy { get; private set; }

        /// <summary>How far the pharmacy stands from the start house at least.</summary>
        public float PharmacyDistanceMetres { get; private set; }

        public CityPlan WithPharmacy(StartHouseBlueprint pharmacy, float minDistanceMetres)
        {
            Pharmacy = pharmacy ?? throw new ArgumentNullException(nameof(pharmacy));
            PharmacyDistanceMetres = minDistanceMetres;
            return this;
        }

        /// <summary>What grows between the start house and the pharmacy; null for nothing.</summary>
        public WaySettings Way { get; private set; }

        public CityPlan WithWay(WaySettings way)
        {
            Way = way ?? throw new ArgumentNullException(nameof(way));
            return this;
        }

        public CityPlan WithVegetation(VegetationSettings vegetation)
        {
            Vegetation = vegetation ?? throw new ArgumentNullException(nameof(vegetation));
            return this;
        }
    }
}

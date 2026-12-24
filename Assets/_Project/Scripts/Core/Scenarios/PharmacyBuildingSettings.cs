using System;
using Stilargo.Core.Capture;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// The pharmacy as a building, from <c>building</c> in <c>Pharmacy.json</c>: what sets it apart from the start house,
    /// how far from it it stands and what lies in its furniture. Everything else is as in <c>StartHouse.json</c>. The seed
    /// goes with the other values: changing any of them gives other rooms.
    /// </summary>
    public sealed class PharmacyBuildingSettings
    {
        public const int DefaultSeed = 3;
        public const int DefaultWidthCells = 24;
        public const int DefaultDepthCells = 20;
        public const int DefaultStoreys = 1;
        public const int DefaultMinRoomCells = 8;
        public const int DefaultMaxRoomCells = 15;
        public const float DefaultMinDistanceMetres = 40f;
        public const string DefaultTemplateKey = "Pharmacy";

        public int Seed { get; private set; } = DefaultSeed;

        public int WidthCells { get; private set; } = DefaultWidthCells;

        public int DepthCells { get; private set; } = DefaultDepthCells;

        public int Storeys { get; private set; } = DefaultStoreys;

        public int MinRoomCells { get; private set; } = DefaultMinRoomCells;

        public int MaxRoomCells { get; private set; } = DefaultMaxRoomCells;

        /// <summary>It stands on the nearest open plot whose middle is at least this far from the start house.</summary>
        public float MinDistanceMetres { get; private set; } = DefaultMinDistanceMetres;

        /// <summary>The <c>Interiors.json</c> template that names its rooms.</summary>
        public string TemplateKey { get; private set; } = DefaultTemplateKey;

        /// <summary>What its containers hold besides money.</summary>
        public HouseStock Stock { get; private set; } = new HouseStock(HouseStock.DefaultBandages, HouseStock.DefaultBottles, HouseStock.DefaultPlanks);

        public PharmacyBuildingSettings WithSeed(int seed)
        {
            Seed = seed;
            return this;
        }

        public PharmacyBuildingSettings WithSize(int widthCells, int depthCells, int storeys)
        {
            WidthCells = widthCells;
            DepthCells = depthCells;
            Storeys = storeys;
            return this;
        }

        public PharmacyBuildingSettings WithRoomCells(int minCells, int maxCells)
        {
            MinRoomCells = minCells;
            MaxRoomCells = maxCells;
            return this;
        }

        public PharmacyBuildingSettings WithMinDistance(float metres)
        {
            if (!(metres >= 0f) || float.IsInfinity(metres))
            {
                throw new ArgumentOutOfRangeException(nameof(metres), metres, "The distance to the start house must be zero or more.");
            }

            MinDistanceMetres = metres;
            return this;
        }

        public PharmacyBuildingSettings WithTemplate(string templateKey)
        {
            TemplateKey = templateKey;
            return this;
        }

        public PharmacyBuildingSettings WithStock(HouseStock stock)
        {
            Stock = stock ?? throw new ArgumentNullException(nameof(stock));
            return this;
        }

        /// <summary>The pharmacy's interior settings: those of the start house with its own size, rooms and names.</summary>
        public StartHouseSettings BasedOn(StartHouseSettings startHouse)
        {
            return (startHouse ?? throw new ArgumentNullException(nameof(startHouse))).Copy()
                .WithSize(WidthCells, DepthCells, Storeys)
                .WithRoomCells(MinRoomCells, MaxRoomCells)
                .WithTemplate(TemplateKey)
                .Validated();
        }
    }
}

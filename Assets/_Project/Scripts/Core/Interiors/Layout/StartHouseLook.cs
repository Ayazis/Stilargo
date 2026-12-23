using System;
using Stilargo.Core.Hud;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// How the grey-box start house is built in 3D, from <c>StartHouse.json</c>: wall, floor, opening and furniture
    /// heights, the cutaway wall height, the open ground around it and placeholder colours (PBR-valid, swapped for
    /// authored materials later).
    /// </summary>
    public sealed class StartHouseLook
    {
        public const float DefaultWallThicknessMetres = 0.2f;
        public const float DefaultFloorThicknessMetres = 0.2f;
        public const float DefaultWindowSillMetres = 0.9f;
        public const float DefaultGroundWindowTopMetres = 2.8f;
        public const float DefaultUpperWindowTopMetres = 2.3f;
        public const float DefaultDoorTopMetres = 2.3f;
        public const float DefaultLowFurnitureMetres = 0.9f;
        public const float DefaultTallFurnitureMetres = 2f;
        public const float DefaultCutawayWallMetres = 0.6f;
        public const float DefaultGroundMarginMetres = 4f;
        public const float DefaultTreeClearanceMetres = 9f;
        public const string DefaultWallColor = "#B9B2A4";
        public const string DefaultFloorColor = "#7E6650";
        public const string DefaultRoofColor = "#7A4E40";
        public const string DefaultStairColor = "#8C7660";
        public const string DefaultLowFurnitureColor = "#6E5A46";
        public const string DefaultTallFurnitureColor = "#4E4438";

        public float WallThicknessMetres { get; private set; } = DefaultWallThicknessMetres;

        public float FloorThicknessMetres { get; private set; } = DefaultFloorThicknessMetres;

        public float WindowSillMetres { get; private set; } = DefaultWindowSillMetres;

        /// <summary>Ground-floor windows are taller than the upper ones, so the two storeys read differently from outside.</summary>
        public float GroundWindowTopMetres { get; private set; } = DefaultGroundWindowTopMetres;

        public float UpperWindowTopMetres { get; private set; } = DefaultUpperWindowTopMetres;

        public float DoorTopMetres { get; private set; } = DefaultDoorTopMetres;

        public float LowFurnitureMetres { get; private set; } = DefaultLowFurnitureMetres;

        public float TallFurnitureMetres { get; private set; } = DefaultTallFurnitureMetres;

        /// <summary>Height the walls facing the camera are cut down to while a floor is viewed.</summary>
        public float CutawayWallMetres { get; private set; } = DefaultCutawayWallMetres;

        /// <summary>Open ground kept around the house on its plot.</summary>
        public float GroundMarginMetres { get; private set; } = DefaultGroundMarginMetres;

        /// <summary>No street tree stands closer to the house than this, so no crown hides it.</summary>
        public float TreeClearanceMetres { get; private set; } = DefaultTreeClearanceMetres;

        public HudColor WallColor { get; private set; } = HudColor.Parse(DefaultWallColor);

        public HudColor FloorColor { get; private set; } = HudColor.Parse(DefaultFloorColor);

        public HudColor RoofColor { get; private set; } = HudColor.Parse(DefaultRoofColor);

        public HudColor StairColor { get; private set; } = HudColor.Parse(DefaultStairColor);

        public HudColor LowFurnitureColor { get; private set; } = HudColor.Parse(DefaultLowFurnitureColor);

        public HudColor TallFurnitureColor { get; private set; } = HudColor.Parse(DefaultTallFurnitureColor);

        public StartHouseLook WithThickness(float wallMetres, float floorMetres)
        {
            WallThicknessMetres = RequirePositive(wallMetres, nameof(wallMetres));
            FloorThicknessMetres = RequirePositive(floorMetres, nameof(floorMetres));
            return this;
        }

        public StartHouseLook WithOpenings(float windowSillMetres, float doorTopMetres)
        {
            WindowSillMetres = RequirePositive(windowSillMetres, nameof(windowSillMetres));
            DoorTopMetres = RequirePositive(doorTopMetres, nameof(doorTopMetres));
            return this;
        }

        public StartHouseLook WithWindowTops(float groundMetres, float upperMetres)
        {
            GroundWindowTopMetres = RequirePositive(groundMetres, nameof(groundMetres));
            UpperWindowTopMetres = RequirePositive(upperMetres, nameof(upperMetres));
            return this;
        }

        /// <summary>Height above the floor of the top of a window on this floor (0 is the ground floor).</summary>
        public float WindowTopMetres(int floor)
        {
            return floor == 0 ? GroundWindowTopMetres : UpperWindowTopMetres;
        }

        public StartHouseLook WithFurniture(float lowMetres, float tallMetres)
        {
            LowFurnitureMetres = RequirePositive(lowMetres, nameof(lowMetres));
            TallFurnitureMetres = RequirePositive(tallMetres, nameof(tallMetres));
            return this;
        }

        public StartHouseLook WithCutaway(float wallMetres, float groundMarginMetres)
        {
            CutawayWallMetres = RequirePositive(wallMetres, nameof(wallMetres));
            GroundMarginMetres = RequirePositive(groundMarginMetres, nameof(groundMarginMetres));
            return this;
        }

        public StartHouseLook WithTreeClearance(float metres)
        {
            TreeClearanceMetres = RequirePositive(metres, nameof(metres));
            return this;
        }

        public StartHouseLook WithShellColors(HudColor wall, HudColor floor, HudColor roof)
        {
            WallColor = wall;
            FloorColor = floor;
            RoofColor = roof;
            return this;
        }

        public StartHouseLook WithFittingColors(HudColor stairs, HudColor lowFurniture, HudColor tallFurniture)
        {
            StairColor = stairs;
            LowFurnitureColor = lowFurniture;
            TallFurnitureColor = tallFurniture;
            return this;
        }

        /// <summary>Checks the heights against the storey height: openings and tall furniture fit under the ceiling.</summary>
        public StartHouseLook ValidatedFor(StartHouseSettings layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            float ceiling = layout.StoreyHeightMetres - FloorThicknessMetres;
            if (Math.Min(GroundWindowTopMetres, UpperWindowTopMetres) <= WindowSillMetres)
            {
                throw new ArgumentException("A window's top must be above its sill.");
            }

            float highestWindow = Math.Max(GroundWindowTopMetres, UpperWindowTopMetres);
            if (highestWindow >= ceiling || DoorTopMetres >= ceiling || TallFurnitureMetres >= ceiling || CutawayWallMetres >= ceiling)
            {
                throw new ArgumentException($"Windows, doors, tall furniture and cutaway walls must stay below the {ceiling} m ceiling.");
            }

            if (WallThicknessMetres >= layout.CellMetres)
            {
                throw new ArgumentException($"Walls ({WallThicknessMetres} m) must be thinner than a layout cell ({layout.CellMetres} m).");
            }

            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }

            return value;
        }
    }
}

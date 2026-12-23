using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>What the city needs to place and build the start house: its layout, settings, look and the player's entry it stands near.</summary>
    public sealed class StartHouseBlueprint
    {
        public StartHouseBlueprint(InteriorLayout layout, StartHouseSettings settings, StartHouseLook look)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Look = look ?? throw new ArgumentNullException(nameof(look));
        }

        public InteriorLayout Layout { get; }

        public StartHouseSettings Settings { get; }

        public StartHouseLook Look { get; }

        public RoomDressingSettings Dressing { get; private set; } = RoomDressingSettings.Bare;

        /// <summary>The props standing in the rooms.</summary>
        public IReadOnlyList<DressingPiece> Props { get; private set; } = Array.Empty<DressingPiece>();

        public StartHouseBlueprint WithDressing(RoomDressingSettings dressing, IReadOnlyList<DressingPiece> props)
        {
            Dressing = dressing ?? throw new ArgumentNullException(nameof(dressing));
            Props = props ?? throw new ArgumentNullException(nameof(props));
            return this;
        }

        /// <summary>What the years did to its walls.</summary>
        public WallWearSettings Wear { get; private set; } = new WallWearSettings();

        public StartHouseBlueprint WithWear(WallWearSettings wear)
        {
            Wear = wear ?? throw new ArgumentNullException(nameof(wear));
            return this;
        }

        /// <summary>A placement that fits the house plus its open margin, in city cells of <paramref name="cityCellMetres"/>.</summary>
        public StartHousePlacement Placement(float cityCellMetres)
        {
            if (!(cityCellMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(cityCellMetres), cityCellMetres, "City cells must have a positive size.");
            }

            return new StartHousePlacement(
                CellsFor(Settings.WidthMetres, cityCellMetres),
                CellsFor(Settings.DepthMetres, cityCellMetres),
                CellsFor(Look.GroundMarginMetres, cityCellMetres));
        }

        private static int CellsFor(float metres, float cityCellMetres)
        {
            return (int)Math.Ceiling(metres / cityCellMetres);
        }
    }
}

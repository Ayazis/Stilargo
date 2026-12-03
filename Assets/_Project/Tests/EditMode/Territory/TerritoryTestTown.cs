using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Territory
{
    /// <summary>
    /// Four 4×4-cell blocks with 4-cell streets between them: West (two buildings), Middle and East in a row, and
    /// North (a church) diagonally across the crossing from West. A lone farm stands outside every block. Blocks link across
    /// up to <see cref="LinkGapCells"/> cells of street.
    /// </summary>
    internal sealed class TerritoryTestTown
    {
        public const int LinkGapCells = 5;
        private const int BlockSize = 4;

        public TerritoryTestTown()
        {
            var blocks = new List<GridRect> { Block(0, 0), Block(8, 0), Block(16, 0), Block(8, 8) };
            West1 = Building(0, 0);
            West2 = Building(2, 0);
            Middle = Building(8, 0);
            East = Building(16, 0);
            North = Building(8, 8, PlotUse.Church);
            Farm = Building(40, 40);
            Blocks = new TerritoryBlocks(blocks, new[] { West1, West2, Middle, East, North, Farm }, LinkGapCells);
            Ledger = FortificationTestHouse.CreateLedger();
            Blue = new HouseClaim(Team.Blue, Ledger);
            Red = new HouseClaim(Team.Red, Ledger);
            Map = new TerritoryMap(Blocks, Ledger);
            Map.TrackBase(Blue);
            Map.TrackBase(Red);
        }

        public GarrisonBuilding West1 { get; }

        public GarrisonBuilding West2 { get; }

        public GarrisonBuilding Middle { get; }

        public GarrisonBuilding East { get; }

        public GarrisonBuilding North { get; }

        public GarrisonBuilding Farm { get; }

        public TerritoryBlocks Blocks { get; }

        public HouseLedger Ledger { get; }

        public HouseClaim Blue { get; }

        public HouseClaim Red { get; }

        public TerritoryMap Map { get; }

        public ClaimedHouse Claim(HouseClaim claim, GarrisonBuilding building)
        {
            if (!claim.TryClaim(building))
            {
                throw new InvalidOperationException("The test town expected the claim to succeed.");
            }

            claim.TryGetHouse(building, out ClaimedHouse house);
            return house;
        }

        private static GridRect Block(int x, int y)
        {
            return new GridRect(new GridPosition(x, y), BlockSize, BlockSize);
        }

        private static GarrisonBuilding Building(int x, int y)
        {
            return Building(x, y, PlotUse.House);
        }

        // A two-by-two-cell building with its door on the street south of it.
        private static GarrisonBuilding Building(int x, int y, PlotUse use)
        {
            var plot = new Plot(new GridRect(new GridPosition(x, y), 2, 2), 1, use);
            return new GarrisonBuilding(plot, Array.Empty<GarrisonSlot>(), new Vector3(x + 1f, 0f, y - 1f));
        }
    }
}

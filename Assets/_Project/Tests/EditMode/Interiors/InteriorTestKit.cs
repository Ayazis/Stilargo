using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Garrison;
using Stilargo.Core.Interiors;

namespace Stilargo.Tests.EditMode.Interiors
{
    /// <summary>Room kinds and templates shaped like the shipped <c>Interiors.json</c>, small enough to read in a test.</summary>
    internal static class InteriorTestKit
    {
        private static readonly FloorPlan Plain = new FloorPlan(new string[0], "Hall");

        public static InteriorSettings Settings()
        {
            var kinds = new[]
            {
                new RoomKind("Hall", "Hall"),
                new RoomKind("Stairwell", "Stairs").WithSearchTime(0.5f),
                new RoomKind("LivingRoom", "Living room"),
                new RoomKind("Bedroom", "Bedroom"),
                new RoomKind("Attic", "Attic"),
                new RoomKind("Belfry", "Belfry"),
                new RoomKind("Nave", "Nave")
            };
            var templates = new[]
            {
                new InteriorTemplate(InteriorSettings.DefaultTemplateKey)
                    .WithGround(new FloorPlan(new[] { "Hall" }, "LivingRoom"))
                    .WithUpper(new FloorPlan(new[] { "Stairwell" }, "Bedroom")),
                new InteriorTemplate(nameof(HouseStyle.Detached)).WithGround(Plain).WithUpper(Plain).WithAttic(),
                new InteriorTemplate(nameof(PlotUse.Church)).WithGround(new FloorPlan(new string[0], "Nave")).WithUpper(Plain)
            };
            return new InteriorSettings(kinds, templates).WithAtticRoom("Attic").WithTowers(2, "Belfry");
        }

        public static Plot Plot(int width, int height, int storeys)
        {
            return new Plot(new GridRect(new GridPosition(0, 0), width, height), storeys);
        }

        public static GarrisonBuilding Building(Plot plot, params GarrisonSlot[] slots)
        {
            return new GarrisonBuilding(plot, slots, Vector3.Zero);
        }

        public static GarrisonSlot Window(int storey)
        {
            return new GarrisonSlot(GarrisonSlotKind.Window, storey, new GarrisonSlotPose(Vector3.Zero, Vector3.UnitX));
        }

        public static GarrisonSlot Roof(int storey)
        {
            return new GarrisonSlot(GarrisonSlotKind.Roof, storey, new GarrisonSlotPose(Vector3.Zero, Vector3.UnitX));
        }
    }
}

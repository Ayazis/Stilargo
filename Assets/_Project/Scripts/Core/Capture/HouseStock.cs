using System;

namespace Stilargo.Core.Capture
{
    /// <summary>How many of each thing for the pack lie spread over a house's furniture, at most one per container.</summary>
    public sealed class HouseStock
    {
        public const int DefaultBandages = 2;
        public const int DefaultBottles = 3;
        public const int DefaultPlanks = 3;

        public HouseStock(int bandages, int bottles, int planks)
        {
            Bandages = RequireCount(bandages, nameof(bandages));
            Bottles = RequireCount(bottles, nameof(bottles));
            Planks = RequireCount(planks, nameof(planks));
        }

        public int Bandages { get; }

        public int Bottles { get; }

        public int Planks { get; }

        private static int RequireCount(int count, string name)
        {
            return count >= 0 ? count : throw new ArgumentOutOfRangeException(name, count, "Must be zero or more.");
        }
    }
}

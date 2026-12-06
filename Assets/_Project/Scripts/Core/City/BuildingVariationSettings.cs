using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Rendering;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Per-copy colour variation of the building models, loaded from <c>BuildingVariation.json</c>. Each building
    /// picks one tint per slot from its own seed, so the same town always looks the same and neighbours differ.
    /// </summary>
    public sealed class BuildingVariationSettings
    {
        private const int PrimeX = 73856093;
        private const int PrimeY = 19349663;
        private const int PrimeSlot = 83492791;

        private readonly List<TintSlot> _slots;

        public BuildingVariationSettings(bool isEnabled, IEnumerable<TintSlot> slots)
        {
            _slots = (slots ?? throw new ArgumentNullException(nameof(slots))).ToList();
            string duplicate = _slots.GroupBy(slot => slot.MaterialPrefix).Where(group => group.Count() > 1).Select(group => group.Key).FirstOrDefault();
            if (duplicate != null)
            {
                throw new ArgumentException($"Two tint slots use the prefix '{duplicate}'.", nameof(slots));
            }

            IsEnabled = isEnabled;
        }

        public static BuildingVariationSettings Off { get; } = new BuildingVariationSettings(false, Array.Empty<TintSlot>());

        public bool IsEnabled { get; }

        public IReadOnlyList<TintSlot> Slots => _slots;

        /// <summary>A seed for the building whose plot starts at <paramref name="corner"/>; the same corner gives the same seed.</summary>
        public static int SeedFor(GridPosition corner)
        {
            return unchecked((corner.X * PrimeX) ^ (corner.Y * PrimeY));
        }

        /// <summary>
        /// The tint for <paramref name="materialName"/> on the building with <paramref name="seed"/>; false when no
        /// slot matches the material or variation is off.
        /// </summary>
        public bool TryTintFor(string materialName, int seed, out LinearColor tint)
        {
            tint = default;
            if (!IsEnabled)
            {
                return false;
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Matches(materialName))
                {
                    tint = Pick(_slots[i].Tints, seed, i);
                    return true;
                }
            }

            return false;
        }

        // Each slot draws with its own stream, so a building's shutters do not follow its plaster.
        private static LinearColor Pick(IReadOnlyList<LinearColor> tints, int seed, int slotIndex)
        {
            var random = new Random(unchecked(seed + (slotIndex * PrimeSlot)));
            return tints[random.Next(tints.Count)];
        }
    }
}

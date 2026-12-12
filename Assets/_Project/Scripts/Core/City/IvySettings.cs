using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// How the ivy on the ruins is shown, loaded from <c>Ivy.json</c>. Each house picks one of the young-growth variants
    /// from its own seed, so the same town always looks the same and neighbouring copies differ.
    /// </summary>
    public sealed class IvySettings
    {
        public const int MaxVariants = 3;
        public const int DefaultVariantsInUse = 1;

        // The house's model is picked from the same seed (HouseVariantPicker), so the ivy draws from a stream of its own.
        private const int VariantSalt = 49979687;

        public IvySettings()
            : this(true, DefaultVariantsInUse, true)
        {
        }

        public IvySettings(bool isShown, int variantsInUse, bool doLeavesCastShadows)
        {
            if (variantsInUse < 1 || variantsInUse > MaxVariants)
            {
                throw new ArgumentOutOfRangeException(nameof(variantsInUse), variantsInUse, $"Use 1 to {MaxVariants} ivy variants.");
            }

            IsShown = isShown;
            VariantsInUse = variantsInUse;
            DoLeavesCastShadows = doLeavesCastShadows;
        }

        public bool IsShown { get; }

        public int VariantsInUse { get; }

        public bool DoLeavesCastShadows { get; }

        /// <summary>The variant, from 0, of the house with <paramref name="seed"/>.</summary>
        public int VariantFor(int seed)
        {
            return new Random(unchecked(seed + VariantSalt)).Next(VariantsInUse);
        }
    }
}

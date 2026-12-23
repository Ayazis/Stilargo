namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>How one wall model has aged, and which of the models with that wear to use.</summary>
    public readonly struct WallWear
    {
        public WallWear(WallWearKind kind, int variant, bool isMirrored)
        {
            Kind = kind;
            Variant = variant;
            IsMirrored = isMirrored;
        }

        public WallWearKind Kind { get; }

        /// <summary>Never negative; the same for the same place.</summary>
        public int Variant { get; }

        /// <summary>Edge models are bare at their left end, seen from their front; mirrored, at their right end.</summary>
        public bool IsMirrored { get; }
    }
}

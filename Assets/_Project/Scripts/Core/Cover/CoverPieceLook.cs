namespace Stilargo.Core.Cover
{
    /// <summary>How the cover object at one point looks: which model, and how it is turned and tilted.</summary>
    public readonly struct CoverPieceLook
    {
        public CoverPieceLook(int variant, float yawDegrees, float tiltDegrees)
        {
            Variant = variant;
            YawDegrees = yawDegrees;
            TiltDegrees = tiltDegrees;
        }

        /// <summary>Index of the model.</summary>
        public int Variant { get; }

        /// <summary>Turn away from standing square to the cover's direction.</summary>
        public float YawDegrees { get; }

        /// <summary>Sideways lean, one end sunk deeper than the other.</summary>
        public float TiltDegrees { get; }
    }
}

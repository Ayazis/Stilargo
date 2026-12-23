namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>An opening broken into a wall, in layout cells from the start of the wall's line.</summary>
    public readonly struct WallHole
    {
        public WallHole(float from, float to, bool isSeeThrough)
        {
            From = from;
            To = to;
            IsSeeThrough = isSeeThrough;
        }

        public float From { get; }

        public float To { get; }

        /// <summary>False for a break above eye height, which only lets sound through.</summary>
        public bool IsSeeThrough { get; }

        public bool Holds(float along, float margin = 0f)
        {
            return along >= From - margin && along <= To + margin;
        }
    }
}

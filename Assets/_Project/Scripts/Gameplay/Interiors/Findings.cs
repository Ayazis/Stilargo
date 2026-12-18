namespace Stilargo.Gameplay.Interiors
{
    /// <summary>What there is to see in an opened container.</summary>
    public readonly struct Findings
    {
        public Findings(bool hasCash, bool hasKey, bool hasRifle)
        {
            HasCash = hasCash;
            HasKey = hasKey;
            HasRifle = hasRifle;
        }

        public bool HasCash { get; }

        public bool HasKey { get; }

        public bool HasRifle { get; }
    }
}

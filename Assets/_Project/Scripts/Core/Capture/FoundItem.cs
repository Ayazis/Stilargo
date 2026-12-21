namespace Stilargo.Core.Capture
{
    /// <summary>One thing a search turned up: what it is and how many (or how much cash) of it.</summary>
    public readonly struct FoundItem
    {
        public FoundItem(FoundKind kind, int amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public FoundKind Kind { get; }

        public int Amount { get; }
    }
}

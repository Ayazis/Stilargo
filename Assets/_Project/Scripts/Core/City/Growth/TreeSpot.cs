namespace Stilargo.Core.City.Growth
{
    /// <summary>Which tree stands where.</summary>
    public readonly struct TreeSpot
    {
        public TreeSpot(WildTree tree, Crown crown)
        {
            Tree = tree;
            Crown = crown;
        }

        public WildTree Tree { get; }

        public Crown Crown { get; }
    }
}

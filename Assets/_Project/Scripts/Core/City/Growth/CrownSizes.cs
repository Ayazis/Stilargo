using System;

namespace Stilargo.Core.City.Growth
{
    /// <summary>How far each tree model's crown reaches from its trunk (<c>Tools/Art/build_trees.py</c>).</summary>
    public static class CrownSizes
    {
        public static float RadiusMetres(WildTree tree)
        {
            switch (tree)
            {
                case WildTree.AshTall:
                    return 4.2f;
                case WildTree.AshForked:
                    return 4.4f;
                case WildTree.Birch:
                    return 2.6f;
                case WildTree.BirchGroup:
                    return 2.7f;
                case WildTree.Plane:
                    return 5f;
                default:
                    throw new ArgumentOutOfRangeException(nameof(tree), tree, "Has no crown size.");
            }
        }
    }
}

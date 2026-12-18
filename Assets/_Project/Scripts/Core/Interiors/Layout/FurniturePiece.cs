using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>A piece of furniture occupying whole layout cells.</summary>
    public sealed class FurniturePiece
    {
        public FurniturePiece(GridRect area, FurnitureHeight height)
        {
            Area = area;
            Height = height;
        }

        public GridRect Area { get; }

        public FurnitureHeight Height { get; }

        public bool BlocksSight => Height == FurnitureHeight.Tall;
    }
}

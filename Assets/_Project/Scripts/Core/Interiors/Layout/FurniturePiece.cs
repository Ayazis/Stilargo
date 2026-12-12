using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>A block of furniture standing on whole layout cells. It is only simulated as something in the way.</summary>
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

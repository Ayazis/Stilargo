using Stilargo.Core.City.Remains;

namespace Stilargo.Core.City.Growth
{
    /// <summary>The circle a tree's leaves cover, seen from above.</summary>
    public readonly struct Crown
    {
        public Crown(GroundPose foot, float radiusMetres)
        {
            Foot = foot;
            RadiusMetres = radiusMetres;
        }

        public GroundPose Foot { get; }

        public float RadiusMetres { get; }

        public float SquareMetres => System.MathF.PI * RadiusMetres * RadiusMetres;
    }
}

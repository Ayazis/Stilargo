using Stilargo.Core.City.Remains;

namespace Stilargo.Core.City.Growth
{
    /// <summary>One patch of grass: which model, where, and its height relative to the model.</summary>
    public readonly struct MeadowSpot
    {
        public MeadowSpot(MeadowTile tile, GroundPose middle, float heightScale)
        {
            Tile = tile;
            Middle = middle;
            HeightScale = heightScale;
        }

        public MeadowTile Tile { get; }

        public GroundPose Middle { get; }

        public float HeightScale { get; }
    }
}

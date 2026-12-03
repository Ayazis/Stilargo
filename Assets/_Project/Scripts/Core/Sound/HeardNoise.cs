using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>Where a listener thinks a sound came from, and how wrong that guess may be.</summary>
    public readonly struct HeardNoise
    {
        public HeardNoise(Vector3 position, float errorRadiusMetres)
        {
            Position = position;
            ErrorRadiusMetres = errorRadiusMetres;
        }

        public Vector3 Position { get; }

        public float ErrorRadiusMetres { get; }
    }
}

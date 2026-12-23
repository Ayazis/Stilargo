using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>One cell an echo comes back over, as if from a source mirrored in the wall.</summary>
    public readonly struct SoundEcho
    {
        public SoundEcho(Vector3 centre, SoundOrigin mirrored)
        {
            Centre = centre;
            Mirrored = mirrored;
        }

        public Vector3 Centre { get; }

        public SoundOrigin Mirrored { get; }
    }
}

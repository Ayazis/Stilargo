using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>How a sound reaches the player's ears.</summary>
    public readonly struct HeardSound
    {
        public HeardSound(Vector3 from, float openness)
        {
            From = from;
            Openness = openness;
        }

        /// <summary>Where it seems to come from: as far away as the way it took, in the direction it arrives from.</summary>
        public Vector3 From { get; }

        /// <summary>1 for a sound with nothing in the way, down to 0 for one that only comes through walls.</summary>
        public float Openness { get; }
    }
}

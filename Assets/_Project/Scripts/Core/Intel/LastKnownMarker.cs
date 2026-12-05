using System.Numerics;

namespace Stilargo.Core.Intel
{
    /// <summary>Where an enemy was last seen, and how long ago.</summary>
    public sealed class LastKnownMarker
    {
        public LastKnownMarker(Vector3 position)
        {
            Position = position;
        }

        public Vector3 Position { get; internal set; }

        public float AgeSeconds { get; internal set; }
    }
}

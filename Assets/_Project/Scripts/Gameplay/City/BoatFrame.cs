using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>The boat as those in it see it: ahead is where it is going, tilted along with it by the waves.</summary>
    internal readonly struct BoatFrame
    {
        public BoatFrame(Vector3 middle, Quaternion tilt, Vector3 heading)
        {
            Middle = middle;
            Up = tilt * Vector3.up;
            Ahead = tilt * heading;
            Starboard = Vector3.Cross(Up, Ahead);
        }

        /// <summary>The middle of the boat at the waterline.</summary>
        public Vector3 Middle { get; }

        public Vector3 Up { get; }

        public Vector3 Ahead { get; }

        public Vector3 Starboard { get; }

        public Vector3 Point(float ahead, float up, float starboard)
        {
            return Middle + (Ahead * ahead) + (Up * up) + (Starboard * starboard);
        }
    }
}

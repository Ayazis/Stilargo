using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Stilargo.Core.Scenarios
{
    /// <summary>A way to run from what hunts a soldier: its corners on the ground, from where the soldier stands.</summary>
    public sealed class EscapeRoute
    {
        // A hunter already at arm's length must not rule out every way, only those that lead closer to it.
        private const float ShareOfStartDistance = 0.9f;

        private readonly IReadOnlyList<Vector3> _corners;

        public EscapeRoute(IReadOnlyList<Vector3> corners)
        {
            _corners = corners != null && corners.Count > 0 ? corners : throw new ArgumentException("A route needs a start.", nameof(corners));
        }

        /// <summary>Whether it stays this far from every hunter, or at least about as far as the soldier is now.</summary>
        public bool AvoidsAll(IEnumerable<Vector3> hunters, float clearanceMetres)
        {
            return hunters.All(hunter => DistanceTo(hunter) >= Math.Min(clearanceMetres, Vector3.Distance(_corners[0], hunter) * ShareOfStartDistance));
        }

        private float DistanceTo(Vector3 point)
        {
            float nearest = Vector3.Distance(_corners[0], point);
            for (int corner = 1; corner < _corners.Count; corner++)
            {
                nearest = Math.Min(nearest, DistanceToLeg(_corners[corner - 1], _corners[corner], point));
            }

            return nearest;
        }

        private static float DistanceToLeg(Vector3 from, Vector3 to, Vector3 point)
        {
            Vector3 leg = to - from;
            float lengthSquared = leg.LengthSquared();
            if (lengthSquared <= 0f)
            {
                return Vector3.Distance(from, point);
            }

            float share = Math.Clamp(Vector3.Dot(point - from, leg) / lengthSquared, 0f, 1f);
            return Vector3.Distance(from + (leg * share), point);
        }
    }
}

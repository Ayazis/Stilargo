using System.Numerics;

namespace Stilargo.Core.Hud
{
    /// <summary>A clickable route to a room or landing. The unit walks there on the normal NavMesh.</summary>
    public sealed class RoomRoute
    {
        public RoomRoute(string label, Vector3 destination)
        {
            Label = label;
            Destination = destination;
        }

        public string Label { get; }

        public Vector3 Destination { get; }
    }
}

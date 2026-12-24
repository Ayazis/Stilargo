using System;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Peeking past a shut door, as if through a scope pushed under it.</summary>
    public sealed class ShutDoorPeek : IPeekPlace
    {
        private readonly Door _door;

        public ShutDoorPeek(Door door)
        {
            _door = door ?? throw new ArgumentNullException(nameof(door));
        }

        public int Floor => _door.Floor;

        public Vector3 Centre => _door.Spot.Centre;

        public bool CanPeek => _door.IsShut;

        // Past the door's own line, which would otherwise block the view.
        public float EyeAheadMetres => 0.15f;

        public Vector3 KneelingSpot(Vector3 point, float standOffMetres)
        {
            return _door.Spot.InFrontOn(point, standOffMetres);
        }

        public Vector3 AheadFrom(Vector3 point)
        {
            return _door.Spot.Across * -_door.Spot.SideOf(point);
        }

        public bool IsSeen(Func<Vector3, bool> isVisible)
        {
            return _door.Spot.IsSeen(isVisible);
        }
    }
}

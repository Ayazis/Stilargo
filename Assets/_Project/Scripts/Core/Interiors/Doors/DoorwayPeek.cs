using System;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Peeking round the frame of an open doorway, kneeling beside the opening with the wall as cover.</summary>
    public sealed class DoorwayPeek : IPeekPlace
    {
        // From the edge of the opening to the middle of the soldier.
        private const float BesideFrameMetres = 0.35f;

        private readonly Door _door;
        private readonly float _halfWidthMetres;

        public DoorwayPeek(Door door, float widthMetres)
        {
            _door = door ?? throw new ArgumentNullException(nameof(door));
            _halfWidthMetres = widthMetres > 0f ? widthMetres / 2f : throw new ArgumentOutOfRangeException(nameof(widthMetres), widthMetres, "Must be positive.");
        }

        public int Floor => _door.Floor;

        public Vector3 Centre => _door.Spot.Centre;

        public bool CanPeek => !_door.IsShut;

        public float EyeAheadMetres => 0.15f;

        public Vector3 KneelingSpot(Vector3 point, float standOffMetres)
        {
            Vector3 along = new Vector3(_door.Spot.Across.Z, 0f, -_door.Spot.Across.X);
            float side = Vector3.Dot(point - Centre, along) < 0f ? -1f : 1f;
            return _door.Spot.InFrontOn(point, standOffMetres) + (along * (side * (_halfWidthMetres + BesideFrameMetres)));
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

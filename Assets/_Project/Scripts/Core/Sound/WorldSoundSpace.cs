using System;
using System.Numerics;
using Stilargo.Core.Fog;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// The match's world as a sound meets it: the start house's walls, doors, stairs and holes, and outdoors the buildings the
    /// fog of war knows. Other buildings are solid blocks. Upper storeys exist only inside the start house.
    /// </summary>
    public sealed class WorldSoundSpace : ISoundSpace
    {
        private const float SamplesPerCell = 2f;
        private const int GroundStorey = 0;

        private readonly VisibilityGrid _grid;
        private readonly InteriorSight _house;
        private readonly float _earHeightMetres;

        public WorldSoundSpace(VisibilityGrid grid, float earHeightMetres)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (!(earHeightMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(earHeightMetres), earHeightMetres, "Must be a positive number.");
            }

            _house = grid.Interior?.Sight;
            _earHeightMetres = earHeightMetres;
        }

        public Vector3 GridOrigin => _house == null ? Vector3.Zero : ToVector(_house.Origin);

        public float CellMetres => _house == null ? _grid.CellSize : _house.CellSize;

        public int StoreyCount => _house == null ? 1 : _house.Layout.Floors.Count;

        public int StoreyAt(Vector3 point)
        {
            return IsIndoors(point) ? _house.FloorAt(ToPoint(point)) : GroundStorey;
        }

        public float HeightOf(int storey)
        {
            return GridOrigin.Y + (_house == null ? 0f : storey * _house.StoreyHeight);
        }

        public bool IsOpenTo(Vector3 point, int otherStorey)
        {
            return IsIndoors(point) && _house.IsOpenTo(ToPoint(point), otherStorey);
        }

        public SoundBarrier Between(Vector3 from, Vector3 to)
        {
            bool startsIndoors = IsIndoors(from);
            bool endsIndoors = IsIndoors(to);
            if (startsIndoors != endsIndoors && StoreyAt(startsIndoors ? from : to) != GroundStorey)
            {
                return SoundBarrier.Solid;
            }

            SoundBarrier house = _house == null ? SoundBarrier.None : _house.SoundBarrierBetween(ToPoint(from), ToPoint(to));
            bool isOnlyHouse = startsIndoors && endsIndoors;
            return house == SoundBarrier.Solid || isOnlyHouse || IsClearOutdoors(from, to) ? house : SoundBarrier.Solid;
        }

        // Going into a building stops the sound. Coming out of one doesn't: soldiers shoot from windows.
        private bool IsClearOutdoors(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float length = new Vector2(way.X, way.Z).Length();
            int samples = (int)MathF.Ceiling(length * SamplesPerCell / _grid.CellSize);
            bool wasInBuilding = IsInBuilding(from);
            for (int i = 1; i <= samples; i++)
            {
                bool isInBuilding = IsInBuilding(from + (way * ((float)i / samples)));
                if (isInBuilding && !wasInBuilding)
                {
                    return false;
                }

                wasInBuilding = isInBuilding;
            }

            return true;
        }

        // To the fog the start house is a solid block too, but its real walls are checked instead.
        private bool IsInBuilding(Vector3 point)
        {
            return !IsIndoors(point) && _grid.IsObstacleAt(ToPoint(point), _earHeightMetres);
        }

        private bool IsIndoors(Vector3 point)
        {
            return _house != null && _house.Contains(ToPoint(point));
        }

        private static WorldPoint ToPoint(Vector3 vector)
        {
            return new WorldPoint(vector.X, vector.Y, vector.Z);
        }

        private static Vector3 ToVector(WorldPoint point)
        {
            return new Vector3(point.X, point.Y, point.Z);
        }
    }
}

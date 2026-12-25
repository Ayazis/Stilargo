using System;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Fog;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// The match's world as a sound meets it: the walls, doors, stairs and holes of the houses that can be walked into, and
    /// outdoors the buildings the fog of war knows. Other buildings are solid blocks. Upper storeys exist only inside those
    /// houses. The grid is laid out for the start house; the others share its cell size, storey height and grid lines.
    /// </summary>
    public sealed class WorldSoundSpace : ISoundSpace
    {
        private const float SamplesPerCell = 2f;
        private const int GroundStorey = 0;

        private readonly VisibilityGrid _grid;
        private readonly InteriorSight[] _houses;
        private readonly int _storeyCount;
        private readonly float _earHeightMetres;
        private BuildingMap _buildings;

        public WorldSoundSpace(VisibilityGrid grid, float earHeightMetres)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (!(earHeightMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(earHeightMetres), earHeightMetres, "Must be a positive number.");
            }

            _houses = grid.Interiors.Select(interior => interior.Sight).ToArray();
            _storeyCount = _houses.Select(house => house.Layout.Floors.Count).DefaultIfEmpty(1).Max();
            _earHeightMetres = earHeightMetres;
        }

        private InteriorSight StartHouse => _houses.Length > 0 ? _houses[0] : null;

        public Vector3 GridOrigin => StartHouse == null ? Vector3.Zero : ToVector(StartHouse.Origin);

        public float CellMetres => StartHouse == null ? _grid.CellSize : StartHouse.CellSize;

        public int StoreyCount => _storeyCount;

        public int StoreyAt(Vector3 point)
        {
            return StoreyIn(HouseAt(point), point);
        }

        public float HeightOf(int storey)
        {
            return GridOrigin.Y + (StartHouse == null ? 0f : storey * StartHouse.StoreyHeight);
        }

        public bool IsOpenTo(Vector3 point, int otherStorey)
        {
            InteriorSight house = HouseAt(point);
            return house != null && otherStorey < house.Layout.Floors.Count && house.IsOpenTo(ToPoint(point), otherStorey);
        }

        public SoundBarrier Between(Vector3 from, Vector3 to)
        {
            InteriorSight start = HouseAt(from);
            InteriorSight end = HouseAt(to);
            if (start != null && start == end)
            {
                return start.SoundBarrierBetween(ToPoint(from), ToPoint(to));
            }

            // Upstairs there is no way out of a house.
            if (StoreyIn(start, from) != GroundStorey || StoreyIn(end, to) != GroundStorey)
            {
                return SoundBarrier.Solid;
            }

            SoundBarrier houses = HousesBetween(ToPoint(from), ToPoint(to));
            return houses == SoundBarrier.Solid || IsClearOutdoors(from, to) ? houses : SoundBarrier.Solid;
        }

        private SoundBarrier HousesBetween(WorldPoint from, WorldPoint to)
        {
            var barrier = SoundBarrier.None;
            foreach (InteriorSight house in _houses)
            {
                SoundBarrier walls = house.SoundBarrierBetween(from, to);
                if (walls == SoundBarrier.Solid)
                {
                    return walls;
                }

                if (walls != SoundBarrier.None)
                {
                    barrier = walls;
                }
            }

            return barrier;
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

        // To the fog a walkable house is a solid block too, but its real walls are checked instead. The quicker question
        // comes first: most of the way is open ground.
        private bool IsInBuilding(Vector3 point)
        {
            return Buildings.IsBuiltAt(point) && HouseAt(point) == null;
        }

        // Read at the first sound: by then the town's buildings are known to the grid, and they don't change.
        private BuildingMap Buildings => _buildings ??= new BuildingMap(
            _grid.Width, _grid.Height, _grid.CellSize, middle => _grid.IsObstacleAt(ToPoint(middle), _earHeightMetres));

        private static int StoreyIn(InteriorSight house, Vector3 point)
        {
            return house == null ? GroundStorey : house.FloorAt(ToPoint(point));
        }

        private InteriorSight HouseAt(Vector3 point)
        {
            WorldPoint position = ToPoint(point);
            foreach (InteriorSight house in _houses)
            {
                if (house.Contains(position))
                {
                    return house;
                }
            }

            return null;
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

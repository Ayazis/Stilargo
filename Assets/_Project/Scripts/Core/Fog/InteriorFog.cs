using System;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Fog
{
    /// <summary>Separate fine-grid exploration for each storey. The city fog still owns all outdoor terrain.</summary>
    public sealed class InteriorFog
    {
        private const float HalfCell = 0.5f;
        private const int SamplesPerLayoutCell = 3;
        private readonly VisibilityState[][] _states;
        private WorldPoint? _openingPoint;

        public InteriorFog(InteriorSight sight)
        {
            Sight = sight ?? throw new ArgumentNullException(nameof(sight));
            _states = new VisibilityState[sight.Layout.Floors.Count][];
            for (int level = 0; level < _states.Length; level++)
            {
                _states[level] = new VisibilityState[Width * Depth];
            }
        }

        public InteriorSight Sight { get; }
        public int Width => Sight.Layout.WidthCells * SamplesPerLayoutCell;
        public int Depth => Sight.Layout.DepthCells * SamplesPerLayoutCell;
        private float SampleSize => Sight.CellSize / SamplesPerLayoutCell;

        // Inside the house, start with just the room; the streets show through its windows from the first refresh.
        // Once the survivor steps away, normal sight through openings takes over indoors.
        public void StartInRoom(WorldPoint position)
        {
            _openingPoint = position;
        }

        public VisibilityState StateAt(WorldPoint point)
        {
            int x = Math.Min(Width - 1, SampleAt(point.X - Sight.Origin.X));
            int y = Math.Min(Depth - 1, SampleAt(point.Z - Sight.Origin.Z));
            return _states[Sight.FloorAt(point)][y * Width + x];
        }

        public void CopyFloorTo(int floor, VisibilityState[] destination)
        {
            _states[floor].CopyTo(destination, 0);
        }

        public void BeginRefresh()
        {
            foreach (VisibilityState[] floor in _states)
            {
                for (int i = 0; i < floor.Length; i++)
                {
                    if (floor[i] == VisibilityState.Visible)
                    {
                        floor[i] = VisibilityState.Explored;
                    }
                }
            }
        }

        /// <summary>
        /// Reveals the house cells this source sees, out of those <paramref name="mayReveal"/> lets through. The city
        /// grid reveals the streets on its own.
        /// </summary>
        public void Reveal(WorldPoint source, float range, Func<WorldPoint, bool> mayReveal)
        {
            WorldPoint corner = Sight.Origin;
            if (source.X + range < corner.X || source.X - range > corner.X + Sight.Width
                || source.Z + range < corner.Z || source.Z - range > corner.Z + Sight.Depth)
            {
                return;
            }

            bool inside = Sight.Contains(source);
            int floor = inside ? Sight.FloorAt(source) : 0;
            bool opening = inside && IsOpening(source);
            GridRect area = opening ? Sight.Layout.StartRoom.Area : Sight.Layout.Ground.Footprint;
            int minX = Math.Max(area.Min.X * SamplesPerLayoutCell, SampleAt(source.X - range - corner.X));
            int minY = Math.Max(area.Min.Y * SamplesPerLayoutCell, SampleAt(source.Z - range - corner.Z));
            int maxX = Math.Min(area.XMax * SamplesPerLayoutCell - 1, SampleAt(source.X + range - corner.X));
            int maxY = Math.Min(area.YMax * SamplesPerLayoutCell - 1, SampleAt(source.Z + range - corner.Z));
            float height = inside ? source.Y : corner.Y;
            RevealOn(floor, (minX, minY, maxX, maxY), target => IsSeen(target, (source, range), mayReveal), height);
            if (inside && !opening)
            {
                RevealThroughFloor(source, range, floor - 1, mayReveal);
                RevealThroughFloor(source, range, floor + 1, mayReveal);
            }
        }

        private void RevealThroughFloor(WorldPoint source, float range, int floor, Func<WorldPoint, bool> mayReveal)
        {
            if (floor < 0 || floor >= _states.Length)
            {
                return;
            }

            float height = Sight.Origin.Y + (floor * Sight.StoreyHeight);
            foreach (FloorArea seen in Sight.SeenThroughFloor(source, floor))
            {
                var samples = (
                    Math.Max(0, (int)MathF.Floor(seen.West * SamplesPerLayoutCell)), Math.Max(0, (int)MathF.Floor(seen.South * SamplesPerLayoutCell)),
                    Math.Min(Width - 1, (int)MathF.Floor(seen.East * SamplesPerLayoutCell)), Math.Min(Depth - 1, (int)MathF.Floor(seen.North * SamplesPerLayoutCell)));
                RevealOn(floor, samples, target => IsSeen(target, (source, range), mayReveal), height);
            }
        }

        private bool IsSeen(WorldPoint target, (WorldPoint Position, float Range) source, Func<WorldPoint, bool> mayReveal)
        {
            return DistanceSquared(source.Position, target) <= source.Range * source.Range
                && mayReveal(target) && Sight.IsClear(source.Position, target);
        }

        private void RevealOn(int floor, (int MinX, int MinY, int MaxX, int MaxY) samples, Func<WorldPoint, bool> isSeen, float height)
        {
            WorldPoint corner = Sight.Origin;
            VisibilityState[] states = _states[floor];
            for (int y = samples.MinY; y <= samples.MaxY; y++)
            {
                float worldZ = corner.Z + (y + HalfCell) * SampleSize;
                for (int x = samples.MinX; x <= samples.MaxX; x++)
                {
                    int index = y * Width + x;
                    if (states[index] == VisibilityState.Visible)
                    {
                        continue;
                    }

                    float worldX = corner.X + (x + HalfCell) * SampleSize;
                    if (isSeen(new WorldPoint(worldX, height, worldZ)))
                    {
                        states[index] = VisibilityState.Visible;
                    }
                }
            }
        }

        private int SampleAt(float offset)
        {
            return (int)MathF.Floor(offset / SampleSize);
        }

        private bool IsOpening(WorldPoint source)
        {
            if (!_openingPoint.HasValue)
            {
                return false;
            }

            if (Sight.FloorAt(source) == 0 && DistanceSquared(source, _openingPoint.Value) <= Sight.CellSize * Sight.CellSize)
            {
                return true;
            }

            _openingPoint = null;
            return false;
        }

        private static float DistanceSquared(WorldPoint a, WorldPoint b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return dx * dx + dz * dz;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// Fog of war state per cell. Cell (0, 0) starts at the world origin; cell x spans world X
    /// [x * CellSize, (x + 1) * CellSize) and cell y spans world Z the same way.
    /// </summary>
    public sealed class VisibilityGrid : IFogView
    {
        private const float HalfCell = 0.5f;

        private readonly SeenCells _cells;
        private readonly int _cellCount;
        private readonly ExploredGround _explored;
        // Parallel lists: the memo at index i remembers what the source at index i can see.
        private readonly List<IVisionSource> _sources = new List<IVisionSource>();
        private readonly List<SightMemo> _memos = new List<SightMemo>();
        private readonly List<InteriorFog> _interiors = new List<InteriorFog>();
        private IEnumerator _refreshUnderWay;
        private SightLines _sightLines;

        public VisibilityGrid(int width, int height, float cellSize)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be positive.");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "Height must be positive.");
            }

            if (!(cellSize > 0f) || float.IsInfinity(cellSize))
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), cellSize, "Cell size must be a positive finite number.");
            }

            Width = width;
            Height = height;
            CellSize = cellSize;
            _cellCount = width * height;
            _explored = new ExploredGround(width, height, cellSize);
            _cells = new SeenCells(_cellCount, index => _explored.Add(index % width, index / width));
        }

        public event Action Refreshed;

        /// <summary>The fog inside each house that can be walked into, the start house first.</summary>
        public IReadOnlyList<InteriorFog> Interiors => _interiors;

        /// <summary>The fog inside the start house; null without one.</summary>
        public InteriorFog Interior => _interiors.Count > 0 ? _interiors[0] : null;

        /// <summary>Adds a house that can be walked into; call once per house, the start house first.</summary>
        public void UseInterior(InteriorSight sight)
        {
            _interiors.Add(new InteriorFog(sight));
        }

        public int Width { get; }

        public int Height { get; }

        public float CellSize { get; }

        /// <summary>
        /// From now on a source only reveals cells it has a line of sight to: a cell is hidden when an obstacle at least
        /// as tall as the source's eyes stands between them. The first obstacle itself is revealed, so facades show.
        /// The obstacles are read once, here: the blocker must not change afterwards.
        /// </summary>
        public void UseSightBlocker(ISightBlocker blocker)
        {
            _sightLines = new SightLines(Width, Height, blocker);
            foreach (SightMemo memo in _memos)
            {
                memo.Forget();
            }
        }

        public void Register(IVisionSource source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (_sources.Contains(source))
            {
                throw new InvalidOperationException("Vision source is already registered.");
            }

            _sources.Add(source);
            _memos.Add(new SightMemo());
        }

        public bool Unregister(IVisionSource source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            int index = _sources.IndexOf(source);
            if (index < 0)
            {
                return false;
            }

            _sources.RemoveAt(index);
            _memos.RemoveAt(index);
            return true;
        }

        /// <summary>False after <see cref="DisableFog"/>: every cell is visible, so the whole map and every enemy show.</summary>
        public bool IsFogEnabled { get; private set; } = true;

        /// <summary>Lifts the fog of war from the next refresh on.</summary>
        public void DisableFog()
        {
            IsFogEnabled = false;
        }

        /// <summary>Brings the fog of war back from the next refresh on; cells seen while it was off stay explored.</summary>
        public void EnableFog()
        {
            IsFogEnabled = true;
        }

        public int Version { get; private set; }

        /// <summary>A whole refresh at once.</summary>
        public void Refresh()
        {
            BeginRefresh();
            while (!ContinueRefresh())
            {
            }
        }

        /// <summary>
        /// Starts a refresh that <see cref="ContinueRefresh"/> works through, so it can be spread over several frames.
        /// Until it ends everyone keeps reading the previous one. A refresh already under way starts over.
        /// </summary>
        public void BeginRefresh()
        {
            _cells.BeginRefresh();
            foreach (InteriorFog interior in _interiors)
            {
                interior.BeginRefresh();
            }

            _refreshUnderWay = RevealRowByRow(_sources.ToArray());
        }

        /// <summary>Does the next small part of the refresh; true once it has ended and shows.</summary>
        public bool ContinueRefresh()
        {
            if (_refreshUnderWay == null)
            {
                throw new InvalidOperationException($"Call {nameof(BeginRefresh)} first.");
            }

            if (IsFogEnabled && _refreshUnderWay.MoveNext())
            {
                return false;
            }

            _refreshUnderWay = null;
            Version += ShowRefreshed() ? 1 : 0;
            Refreshed?.Invoke();
            return true;
        }

        public VisibilityState GetState(int x, int y)
        {
            if (!IsInside(x, y))
            {
                throw new ArgumentOutOfRangeException(nameof(x), $"Cell ({x}, {y}) is outside the {Width}x{Height} grid.");
            }

            return _cells[ToIndex(x, y)];
        }

        /// <summary>Copies every cell's state at once; cell (x, y) lands at index (y * Width) + x.</summary>
        public void CopyStatesTo(VisibilityState[] destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (destination.Length != _cellCount)
            {
                throw new ArgumentException($"Needs room for exactly {_cellCount} cells.", nameof(destination));
            }

            _cells.CopyTo(destination);
        }

        public bool IsExploredAround(WorldPoint point)
        {
            return !IsFogEnabled || _explored.IsExploredAround(point);
        }

        public float FarthestExploredDepth(System.Numerics.Vector3 eye, System.Numerics.Vector3 forward)
        {
            return IsFogEnabled ? _explored.FarthestDepth(eye, forward) : float.PositiveInfinity;
        }

        /// <summary>Positions outside the grid count as not visible, so off-map objects stay hidden.</summary>
        public bool IsVisible(WorldPoint position)
        {
            InteriorFog house = IsFogEnabled ? HouseAt(position) : null;
            if (house != null)
            {
                return house.StateAt(position) == VisibilityState.Visible;
            }

            int x = ToCell(position.X);
            int y = ToCell(position.Z);
            return IsInside(x, y) && _cells[ToIndex(x, y)] == VisibilityState.Visible;
        }

        public bool HasLineOfSight(System.Numerics.Vector3 from, System.Numerics.Vector3 to, float eyeHeightMetres)
        {
            return HasLineOfSight(new WorldPoint(from.X, from.Y, from.Z), new WorldPoint(to.X, to.Y, to.Z), eyeHeightMetres);
        }

        /// <summary>
        /// Whether no obstacle at least as tall as the eyes stands between the two points, traced the same way the fog
        /// is. Always true before <see cref="UseSightBlocker"/>, like the fog itself.
        /// </summary>
        public bool HasLineOfSight(WorldPoint from, WorldPoint to, float eyeHeightMetres)
        {
            return IsClearOfHouses(from, to) && IsClearOutdoors(from, to, eyeHeightMetres);
        }

        /// <summary>Whether no wall, shut door or tall furniture of a walkable house stands between the two points.</summary>
        public bool IsClearOfHouses(WorldPoint from, WorldPoint to)
        {
            return IsClearOfHousesBut(null, from, to);
        }

        private bool IsClearOfHousesBut(InteriorFog skipped, WorldPoint from, WorldPoint to)
        {
            foreach (InteriorFog interior in _interiors)
            {
                if (interior != skipped && !interior.Sight.IsClear(from, to))
                {
                    return false;
                }
            }

            return true;
        }

        private InteriorFog HouseAt(WorldPoint point)
        {
            foreach (InteriorFog interior in _interiors)
            {
                if (interior.Sight.Contains(point))
                {
                    return interior;
                }
            }

            return null;
        }

        /// <summary>Whether an obstacle at least this tall stands at a point outdoors.</summary>
        public bool IsObstacleAt(WorldPoint point, float heightMetres)
        {
            return _sightLines != null
                && _sightLines.IsBlocking(new FogCell(ToCell(point.X), ToCell(point.Z)), _sightLines.EyeLevelOf(heightMetres));
        }

        private bool IsClearOutdoors(WorldPoint from, WorldPoint to, float eyeHeightMetres)
        {
            if (_sightLines == null)
            {
                return true;
            }

            var origin = new FogCell(ToCell(from.X), ToCell(from.Z));
            var target = new FogCell(ToCell(to.X), ToCell(to.Z));
            return _sightLines.IsClear(origin, target, _sightLines.EyeLevelOf(eyeHeightMetres));
        }

        // True when anything changed.
        private bool ShowRefreshed()
        {
            if (!IsFogEnabled)
            {
                return _cells.SeeAll();
            }

            bool hasChanged = _cells.EndRefresh();
            foreach (InteriorFog interior in _interiors)
            {
                hasChanged |= interior.EndRefresh();
                // The city's own cells inside a walkable house stay unseen for whoever is in there.
                if (interior.IsAnyVisible)
                {
                    WorldPoint corner = interior.Sight.Origin;
                    _explored.AddBetween(corner, new WorldPoint(corner.X + interior.Sight.Width, corner.Z + interior.Sight.Depth));
                }
            }

            return hasChanged;
        }

        // Pauses after every row of cells. A source may leave in the meantime, and with it the unit it looks from.
        private IEnumerator RevealRowByRow(IVisionSource[] sources)
        {
            foreach (IVisionSource source in sources)
            {
                int index = _sources.IndexOf(source);
                if (index < 0)
                {
                    continue;
                }

                foreach (object row in RevealAround(source, _memos[index]))
                {
                    yield return row;
                }
            }
        }

        // Reads the source once: its properties may be computed from an engine transform on every call.
        private IEnumerable RevealAround(IVisionSource source, SightMemo memo)
        {
            float radius = source.VisionRadius;
            WorldPoint centre = source.Position;
            var min = new FogCell(Math.Max(0, ToCell(centre.X - radius)), Math.Max(0, ToCell(centre.Z - radius)));
            var max = new FogCell(Math.Min(Width - 1, ToCell(centre.X + radius)), Math.Min(Height - 1, ToCell(centre.Z + radius)));
            if (!(radius > 0f) || min.X > max.X || min.Y > max.Y)
            {
                yield break;
            }

            if (_sightLines != null)
            {
                var origin = new FogCell(ToCell(centre.X), ToCell(centre.Z));
                memo.LookFrom(origin, _sightLines.EyeLevelOf(source.EyeHeightMetres), ReachOf(origin, min, max));
            }

            foreach (InteriorFog interior in _interiors)
            {
                foreach (object row in RevealIn(interior, source, (centre, radius), memo))
                {
                    yield return row;
                }
            }

            for (int y = min.Y; y <= max.Y; y++)
            {
                RevealRow(source, (centre, radius), memo, (y, min.X, max.X));
                yield return null;
            }
        }

        private void RevealRow(IVisionSource source, (WorldPoint Centre, float Radius) eye, SightMemo memo, (int Y, int MinX, int MaxX) row)
        {
            float dz = ((row.Y + HalfCell) * CellSize) - eye.Centre.Z;
            float reachSquared = (eye.Radius * eye.Radius) - (dz * dz);
            for (int x = row.MinX; x <= row.MaxX; x++)
            {
                // A cell another source already revealed this refresh needs no line of sight traced to it.
                int index = ToIndex(x, row.Y);
                float dx = ((x + HalfCell) * CellSize) - eye.Centre.X;
                if (dx * dx > reachSquared || _cells.IsSeenNow(index))
                {
                    continue;
                }

                var target = new WorldPoint(eye.Centre.X + dx, eye.Centre.Z + dz);
                if (source.Covers(target) && CanSee(memo, new FogCell(x, row.Y)) && CanSeePastHouses(eye.Centre, target))
                {
                    _cells.See(index);
                }
            }
        }

        // From inside a house only its own walls count; the city's obstacles don't.
        private IEnumerable RevealIn(InteriorFog interior, IVisionSource source, (WorldPoint Centre, float Radius) eye, SightMemo memo)
        {
            bool isInside = interior.Sight.Contains(eye.Centre);
            return interior.Reveal(eye.Centre, eye.Radius, point => source.Covers(point)
                && (isInside || (CanSee(memo, new FogCell(ToCell(point.X), ToCell(point.Z))) && IsClearOfHousesBut(interior, eye.Centre, point))));
        }

        // Only the city facade uses the coarse cells inside a footprint. In cutaway view the fine map takes over.
        private bool CanSeePastHouses(WorldPoint source, WorldPoint target)
        {
            foreach (InteriorFog interior in _interiors)
            {
                InteriorSight sight = interior.Sight;
                bool isClear = sight.Contains(target) ? !sight.Contains(source) : sight.IsClear(source, target);
                if (!isClear)
                {
                    return false;
                }
            }

            return true;
        }

        // The farthest the scanned area reaches from the source's cell along either axis.
        private static int ReachOf(FogCell origin, FogCell min, FogCell max)
        {
            int reachX = Math.Max(Math.Abs(min.X - origin.X), Math.Abs(max.X - origin.X));
            int reachY = Math.Max(Math.Abs(min.Y - origin.Y), Math.Abs(max.Y - origin.Y));
            return Math.Max(reachX, reachY);
        }

        private bool CanSee(SightMemo memo, FogCell target)
        {
            if (_sightLines == null)
            {
                return true;
            }

            if (memo.TryRecall(target, out bool isClear))
            {
                return isClear;
            }

            isClear = _sightLines.IsClear(memo.Origin, target, memo.EyeLevel);
            memo.Remember(target, isClear);
            return isClear;
        }

        private int ToCell(float worldCoordinate)
        {
            return (int)Math.Floor(worldCoordinate / CellSize);
        }

        private bool IsInside(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        private int ToIndex(int x, int y)
        {
            return (y * Width) + x;
        }
    }
}

using System;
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

        private readonly VisibilityState[] _states;
        // Parallel lists: the memo at index i remembers what the source at index i can see.
        private readonly List<IVisionSource> _sources = new List<IVisionSource>();
        private readonly List<SightMemo> _memos = new List<SightMemo>();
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
            _states = new VisibilityState[width * height];
        }

        public event Action Refreshed;

        public InteriorFog Interior { get; private set; }

        public void UseInterior(InteriorSight sight)
        {
            Interior = new InteriorFog(sight);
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

        public void Refresh()
        {
            if (!IsFogEnabled)
            {
                Array.Fill(_states, VisibilityState.Visible);
                Refreshed?.Invoke();
                return;
            }

            DemoteVisibleCells();
            Interior?.BeginRefresh();
            for (int i = 0; i < _sources.Count; i++)
            {
                RevealAround(_sources[i], _memos[i]);
            }

            Refreshed?.Invoke();
        }

        public VisibilityState GetState(int x, int y)
        {
            if (!IsInside(x, y))
            {
                throw new ArgumentOutOfRangeException(nameof(x), $"Cell ({x}, {y}) is outside the {Width}x{Height} grid.");
            }

            return _states[ToIndex(x, y)];
        }

        /// <summary>Copies every cell's state at once; cell (x, y) lands at index (y * Width) + x.</summary>
        public void CopyStatesTo(VisibilityState[] destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (destination.Length != _states.Length)
            {
                throw new ArgumentException($"Needs room for exactly {_states.Length} cells.", nameof(destination));
            }

            Array.Copy(_states, destination, _states.Length);
        }

        /// <summary>Positions outside the grid count as not visible, so off-map objects stay hidden.</summary>
        public bool IsVisible(WorldPoint position)
        {
            if (IsFogEnabled && Interior != null && Interior.Sight.Contains(position))
            {
                return Interior.StateAt(position) == VisibilityState.Visible;
            }

            int x = ToCell(position.X);
            int y = ToCell(position.Z);
            return IsInside(x, y) && _states[ToIndex(x, y)] == VisibilityState.Visible;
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
            return (Interior == null || Interior.Sight.IsClear(from, to)) && IsClearOutdoors(from, to, eyeHeightMetres);
        }

        /// <summary>Like <see cref="HasLineOfSight"/>, except that inside the start house sound also passes between storeys.</summary>
        public bool IsSoundClear(WorldPoint from, WorldPoint to, float eyeHeightMetres)
        {
            return (Interior == null || Interior.Sight.IsAudible(from, to)) && IsClearOutdoors(from, to, eyeHeightMetres);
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

        private void DemoteVisibleCells()
        {
            for (int i = 0; i < _states.Length; i++)
            {
                if (_states[i] == VisibilityState.Visible)
                {
                    _states[i] = VisibilityState.Explored;
                }
            }
        }

        // Reads the source once: its properties may be computed from an engine transform on every call.
        private void RevealAround(IVisionSource source, SightMemo memo)
        {
            float radius = source.VisionRadius;
            if (!(radius > 0f))
            {
                return;
            }

            WorldPoint center = source.Position;
            var origin = new FogCell(ToCell(center.X), ToCell(center.Z));
            int minX = Math.Max(0, ToCell(center.X - radius));
            int maxX = Math.Min(Width - 1, ToCell(center.X + radius));
            int minY = Math.Max(0, ToCell(center.Z - radius));
            int maxY = Math.Min(Height - 1, ToCell(center.Z + radius));
            if (minX > maxX || minY > maxY)
            {
                return;
            }

            float radiusSquared = radius * radius;
            if (_sightLines != null)
            {
                int reach = ReachOf(origin, new FogCell(minX, minY), new FogCell(maxX, maxY));
                memo.LookFrom(origin, _sightLines.EyeLevelOf(source.EyeHeightMetres), reach);
            }

            // From inside the house only its own walls count; the city's obstacles don't.
            bool isIndoors = Interior != null && Interior.Sight.Contains(center);
            Interior?.Reveal(center, radius, point => source.Covers(point)
                && (isIndoors || CanSee(memo, new FogCell(ToCell(point.X), ToCell(point.Z)))));

            for (int y = minY; y <= maxY; y++)
            {
                float dz = ((y + HalfCell) * CellSize) - center.Z;
                float dzSquared = dz * dz;
                int rowStart = y * Width;
                for (int x = minX; x <= maxX; x++)
                {
                    // A cell another source already revealed this refresh needs no line of sight traced to it.
                    int index = rowStart + x;
                    float dx = ((x + HalfCell) * CellSize) - center.X;
                    var target = new WorldPoint(center.X + dx, center.Z + dz);
                    if (_states[index] != VisibilityState.Visible
                        && (dx * dx) + dzSquared <= radiusSquared
                        && source.Covers(target)
                        && CanSee(memo, new FogCell(x, y))
                        && CanSeePastHouse(center, target))
                    {
                        _states[index] = VisibilityState.Visible;
                    }
                }
            }
        }

        // Only the city facade uses the coarse cells inside the footprint. In cutaway view the fine map takes over.
        private bool CanSeePastHouse(WorldPoint source, WorldPoint target)
        {
            if (Interior == null)
            {
                return true;
            }

            InteriorSight sight = Interior.Sight;
            if (sight.Contains(target))
            {
                return !sight.Contains(source);
            }

            return sight.IsClear(source, target);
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

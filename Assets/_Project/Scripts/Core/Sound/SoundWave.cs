using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// How one sound spread: which cells it reached, after how many metres and with how much range left. Its memory is
    /// reused, so it is only valid until the next sound is made; keep a copy of what is needed later.
    /// </summary>
    public sealed class SoundWave
    {
        internal const int SourceId = 0;

        private const int NotReached = -1;
        private const int NoParent = -1;

        private readonly List<int> _reached = new List<int>();
        private readonly List<SoundOrigin> _origins = new List<SoundOrigin>();
        private readonly List<int> _parents = new List<int>();
        private readonly float _cornerKeptFraction;
        private int[] _originOf = Array.Empty<int>();
        private float[] _rangeLeft = Array.Empty<float>();
        private SoundGrid _grid;

        internal SoundWave(float cornerKeptFraction)
        {
            _cornerKeptFraction = cornerKeptFraction;
        }

        public Vector3 Source { get; private set; }

        /// <summary>How far the sound carries where nothing is in the way.</summary>
        public float RadiusMetres { get; private set; }

        /// <summary>How far it is heard straight through walls; zero for all but the loudest sounds.</summary>
        public float ThroughWallsMetres { get; private set; }

        public float CellMetres => _grid.CellMetres;

        /// <summary>The cells the sound got to, including the ones it just fails to cross.</summary>
        public int CellCount => _reached.Count;

        public Vector3 CentreOf(int cell)
        {
            return _grid.CentreOf(_reached[cell]);
        }

        public int StoreyOf(int cell)
        {
            return _grid.StoreyOf(_reached[cell]);
        }

        /// <summary>The sound at a point in or on the edge of a reached cell.</summary>
        public SoundSample SampleIn(int cell, Vector3 point)
        {
            return SampleAt(_reached[cell], point);
        }

        /// <summary>The sound at a point in a straight line from one of its origins.</summary>
        public SoundSample SampleFrom(SoundOrigin origin, Vector3 point)
        {
            return origin.At(point, _cornerKeptFraction);
        }

        /// <summary>Where the sound in a reached cell last came from: its source, or the last corner or shut door.</summary>
        public SoundOrigin OriginIn(int cell)
        {
            return OriginOf(_reached[cell]);
        }

        /// <summary>How far the sound went to get to <paramref name="point"/>; infinite where it doesn't come.</summary>
        public float TravelledAt(Vector3 point)
        {
            return IsHeardAlongAWay(point, out int index) ? SampleAt(index, point).TravelledMetres : float.PositiveInfinity;
        }

        /// <summary>
        /// Where the sound seems to come from to someone at <paramref name="listener"/>: the last corner or door it
        /// came past, or its source when that is in a straight line or when it came right through the walls. Corners
        /// nearer than <paramref name="ignoredMetres"/> say nothing about a direction and are skipped.
        /// </summary>
        public Vector3 SeemsToComeFrom(Vector3 listener, float ignoredMetres)
        {
            if (!IsHeardAlongAWay(listener, out int index))
            {
                return Source;
            }

            int origin = _originOf[index];
            while (origin != SourceId && Vector3.Distance(_origins[origin].Position, listener) < ignoredMetres)
            {
                origin = _parents[origin];
            }

            return _origins[origin].Position;
        }

        /// <summary>
        /// The first corner or door the sound took on its way to <paramref name="point"/>, at least
        /// <paramref name="ignoredMetres"/> from the source; the point itself when it is in a straight line.
        /// </summary>
        public Vector3 SetsOffTowards(Vector3 point, float ignoredMetres)
        {
            Vector3 first = point;
            if (!IsHeardAlongAWay(point, out int index))
            {
                return first;
            }

            for (int origin = _originOf[index]; origin != SourceId; origin = _parents[origin])
            {
                if (Vector3.Distance(_origins[origin].Position, Source) >= ignoredMetres)
                {
                    first = _origins[origin].Position;
                }
            }

            return first;
        }

        /// <summary>Whether someone at <paramref name="point"/> hears the sound.</summary>
        public bool Reaches(Vector3 point)
        {
            return RangeLeftAt(point) > 0f || Vector3.Distance(Source, point) <= ThroughWallsMetres;
        }

        /// <summary>How much further the sound could still go from here; zero where it doesn't come.</summary>
        public float RangeLeftAt(Vector3 point)
        {
            int index = _grid.IndexOf(point);
            return index < 0 || !HasReached(index) ? 0f : Math.Max(0f, SampleAt(index, point).RangeLeftMetres);
        }

        internal SoundGrid Grid => _grid;

        internal void Begin(Vector3 source, float radiusMetres, float throughWallsMetres, SoundGrid grid)
        {
            Source = source;
            RadiusMetres = radiusMetres;
            ThroughWallsMetres = throughWallsMetres;
            _grid = grid;
            _reached.Clear();
            _origins.Clear();
            _parents.Clear();
            if (_originOf.Length < grid.CellCount)
            {
                _originOf = new int[grid.CellCount];
                _rangeLeft = new float[grid.CellCount];
            }

            Array.Fill(_originOf, NotReached, 0, grid.CellCount);
        }

        internal bool HasReached(int index)
        {
            return _originOf[index] != NotReached;
        }

        internal float RangeLeftIn(int index)
        {
            return _rangeLeft[index];
        }

        internal SoundOrigin OriginOf(int index)
        {
            return _origins[_originOf[index]];
        }

        internal int OriginIdOf(int index)
        {
            return _originOf[index];
        }

        /// <summary>The grid index of a reached cell.</summary>
        internal int IndexIn(int cell)
        {
            return _reached[cell];
        }

        internal void AddSource(SoundOrigin source)
        {
            AddOrigin(source, NoParent);
        }

        internal int AddOrigin(SoundOrigin origin, int parentId)
        {
            _origins.Add(origin);
            _parents.Add(parentId);
            return _origins.Count - 1;
        }

        internal void Reach(int index, int originId, float rangeLeftMetres)
        {
            if (!HasReached(index))
            {
                _reached.Add(index);
            }

            _originOf[index] = originId;
            _rangeLeft[index] = rangeLeftMetres;
        }

        private bool IsHeardAlongAWay(Vector3 point, out int index)
        {
            index = _grid.IndexOf(point);
            return index >= 0 && HasReached(index) && SampleAt(index, point).RangeLeftMetres > 0f;
        }

        private SoundSample SampleAt(int index, Vector3 point)
        {
            return OriginOf(index).At(point, _cornerKeptFraction);
        }
    }
}

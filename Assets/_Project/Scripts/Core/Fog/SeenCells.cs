using System;
using System.Collections.Generic;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// What has been seen of a map's cells. A refresh gathers what is seen now beside the states that everyone reads, and
    /// changes those all at once when it ends, so it may take several frames. Only cells that were or become visible cost
    /// time, however large the map is.
    /// </summary>
    internal sealed class SeenCells
    {
        private readonly VisibilityState[] _states;
        // The refresh in which each cell was last seen.
        private readonly int[] _lastSeenIn;
        private readonly Action<int> _onFirstSeen;
        private List<int> _visible = new List<int>();
        private List<int> _seenNow = new List<int>();
        // Above zero from the start, or every cell would count as seen in it.
        private int _refresh = 1;

        /// <param name="onFirstSeen">Told about each cell that was never seen before, once it shows.</param>
        public SeenCells(int count, Action<int> onFirstSeen = null)
        {
            _onFirstSeen = onFirstSeen;
            _states = new VisibilityState[count];
            _lastSeenIn = new int[count];
        }

        public VisibilityState this[int index] => _states[index];

        /// <summary>Whether any cell is visible.</summary>
        public bool IsAnyVisible => _visible.Count > 0;

        public void CopyTo(VisibilityState[] destination)
        {
            Array.Copy(_states, destination, _states.Length);
        }

        /// <summary>Starts gathering; what an unfinished refresh had gathered is dropped.</summary>
        public void BeginRefresh()
        {
            _refresh++;
            _seenNow.Clear();
        }

        public bool IsSeenNow(int index)
        {
            return _lastSeenIn[index] == _refresh;
        }

        public void See(int index)
        {
            if (IsSeenNow(index))
            {
                return;
            }

            _lastSeenIn[index] = _refresh;
            _seenNow.Add(index);
        }

        /// <summary>Shows what was gathered; what is no longer seen stays explored. True when any cell changed.</summary>
        public bool EndRefresh()
        {
            bool hasChanged = false;
            foreach (int index in _visible)
            {
                if (!IsSeenNow(index))
                {
                    _states[index] = VisibilityState.Explored;
                    hasChanged = true;
                }
            }

            foreach (int index in _seenNow)
            {
                if (_states[index] == VisibilityState.Unseen)
                {
                    _onFirstSeen?.Invoke(index);
                }

                if (_states[index] != VisibilityState.Visible)
                {
                    _states[index] = VisibilityState.Visible;
                    hasChanged = true;
                }
            }

            (_visible, _seenNow) = (_seenNow, _visible);
            return hasChanged;
        }

        /// <summary>Makes every cell visible at once. True when any cell changed.</summary>
        public bool SeeAll()
        {
            if (_visible.Count == _states.Length)
            {
                return false;
            }

            BeginRefresh();
            for (int index = 0; index < _states.Length; index++)
            {
                See(index);
            }

            return EndRefresh();
        }
    }
}

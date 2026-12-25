using System;
using System.Diagnostics;
using System.Linq;
using Stilargo.Core.Fog;
using UnityEngine;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>
    /// Refreshes the visibility grids at a fixed interval rather than every frame: the player's fog of war and the
    /// rival's, which only its own units fill. A refresh is spread over as many frames as its time limit asks for; done
    /// in one go it held up every fifth frame by 5 ms and more.
    /// </summary>
    public sealed class FogTicker : MonoBehaviour
    {
        private readonly Stopwatch _spent = new Stopwatch();
        private VisibilityGrid[] _grids;
        private VisionSettings _settings;
        private double _nextRefreshTime;
        private int _finishedGrids;
        private bool _hasRefreshed;

        public void Construct(VisionSettings settings, params VisibilityGrid[] grids)
        {
            if (grids == null || grids.Length == 0 || grids.Any(grid => grid == null))
            {
                throw new ArgumentException("Pass at least one grid and no null entries.", nameof(grids));
            }

            if (_grids != null)
            {
                throw new InvalidOperationException($"{nameof(FogTicker)} is already constructed.");
            }

            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _grids = grids.ToArray();
            _finishedGrids = _grids.Length;
        }

        private bool IsRefreshing => _finishedGrids < _grids.Length;

        private void Update()
        {
            if (_grids == null)
            {
                return;
            }

            if (!IsRefreshing && !TryBegin())
            {
                return;
            }

            // The first picture may not wait: until then everything counts as unseen.
            _spent.Restart();
            while (IsRefreshing && (!_hasRefreshed || _spent.Elapsed.TotalMilliseconds < _settings.FogMillisecondsPerFrame))
            {
                _finishedGrids += _grids[_finishedGrids].ContinueRefresh() ? 1 : 0;
            }

            _hasRefreshed |= !IsRefreshing;
        }

        private bool TryBegin()
        {
            double now = Time.timeAsDouble;
            if (now < _nextRefreshTime)
            {
                return false;
            }

            _nextRefreshTime = now + _settings.FogRefreshIntervalSeconds;
            _finishedGrids = 0;
            foreach (VisibilityGrid grid in _grids)
            {
                grid.BeginRefresh();
            }

            return true;
        }
    }
}

using System;
using System.Linq;
using Stilargo.Core.Fog;
using UnityEngine;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>
    /// Refreshes the visibility grids at a fixed interval rather than every frame: the player's fog of war and the
    /// rival's, which only its own units fill.
    /// </summary>
    public sealed class FogTicker : MonoBehaviour
    {
        private VisibilityGrid[] _grids;
        private double _nextRefreshTime;
        private float _refreshIntervalSeconds;

        public void Construct(float refreshIntervalSeconds, params VisibilityGrid[] grids)
        {
            if (grids == null || grids.Length == 0 || grids.Any(grid => grid == null))
            {
                throw new ArgumentException("Pass at least one grid and no null entries.", nameof(grids));
            }

            if (_grids != null)
            {
                throw new InvalidOperationException($"{nameof(FogTicker)} is already constructed.");
            }

            _grids = grids.ToArray();
            _refreshIntervalSeconds = refreshIntervalSeconds;
        }

        private void Update()
        {
            if (_grids == null)
            {
                return;
            }

            double now = Time.timeAsDouble;
            if (now < _nextRefreshTime)
            {
                return;
            }

            _nextRefreshTime = now + _refreshIntervalSeconds;
            foreach (VisibilityGrid grid in _grids)
            {
                grid.Refresh();
            }
        }
    }
}

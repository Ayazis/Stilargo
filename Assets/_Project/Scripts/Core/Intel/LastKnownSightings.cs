using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Intel
{
    /// <summary>
    /// One team's last-known enemy positions. An enemy in sight has no marker; once it leaves sight a marker stays
    /// where it was last seen until it gets old, the team sees that spot again, or the enemy is seen elsewhere.
    /// </summary>
    public sealed class LastKnownSightings
    {
        private readonly IntelSettings _settings;
        private readonly IVisibilityQuery _sight;
        private readonly ISightingSources _sources;
        private readonly Dictionary<ICombatTarget, LastKnownMarker> _lastSeen = new Dictionary<ICombatTarget, LastKnownMarker>();
        private readonly List<LastKnownMarker> _markers = new List<LastKnownMarker>();

        // Reused every tick, so ticking allocates nothing per frame.
        private readonly List<ICombatTarget> _stale = new List<ICombatTarget>();

        public LastKnownSightings(IntelSettings settings, IVisibilityQuery sight, ISightingSources sources)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _sight = sight ?? throw new ArgumentNullException(nameof(sight));
            _sources = sources ?? throw new ArgumentNullException(nameof(sources));
        }

        /// <summary>Markers of enemies out of sight, oldest first.</summary>
        public IReadOnlyList<LastKnownMarker> Markers => _markers;

        public IntelSettings Settings => _settings;

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            foreach (LastKnownMarker marker in _lastSeen.Values)
            {
                marker.AgeSeconds += deltaSeconds;
            }

            SpotEnemies();
            ForgetStale();
            ListOutOfSightMarkers();
        }

        // A visible enemy gets a fresh (age 0) record, which is not shown until it leaves sight.
        private void SpotEnemies()
        {
            foreach (ICombatTarget enemy in _sources.Current)
            {
                if (enemy != null && enemy.IsAlive && _sight.IsVisible(enemy.Position))
                {
                    Refresh(enemy);
                }
            }
        }

        // Markers are only read through Markers each frame, so an enemy's record can be reused instead of replaced.
        private void Refresh(ICombatTarget enemy)
        {
            if (_lastSeen.TryGetValue(enemy, out LastKnownMarker marker))
            {
                marker.Position = enemy.Position;
                marker.AgeSeconds = 0f;
                return;
            }

            _lastSeen[enemy] = new LastKnownMarker(enemy.Position);
        }

        private void ForgetStale()
        {
            _stale.Clear();
            foreach (KeyValuePair<ICombatTarget, LastKnownMarker> pair in _lastSeen)
            {
                if (IsStale(pair.Value))
                {
                    _stale.Add(pair.Key);
                }
            }

            foreach (ICombatTarget enemy in _stale)
            {
                _lastSeen.Remove(enemy);
            }
        }

        private bool IsStale(LastKnownMarker marker)
        {
            return marker.AgeSeconds > _settings.LastKnownMarkerSeconds
                || (marker.AgeSeconds > 0f && _sight.IsVisible(marker.Position));
        }

        // Oldest first. An insertion sort keeps markers of equal age in the order the dictionary lists them, as the
        // stable OrderByDescending did, and the list is only as long as the enemies out of sight.
        private void ListOutOfSightMarkers()
        {
            _markers.Clear();
            foreach (LastKnownMarker marker in _lastSeen.Values)
            {
                if (marker.AgeSeconds > 0f)
                {
                    InsertByAge(marker);
                }
            }
        }

        private void InsertByAge(LastKnownMarker marker)
        {
            int index = _markers.Count;
            while (index > 0 && _markers[index - 1].AgeSeconds < marker.AgeSeconds)
            {
                index--;
            }

            _markers.Insert(index, marker);
        }
    }
}

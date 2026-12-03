using System;
using System.Collections.Generic;
using System.Linq;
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
            _markers.Clear();
            _markers.AddRange(_lastSeen.Values.Where(marker => marker.AgeSeconds > 0f).OrderByDescending(marker => marker.AgeSeconds));
        }

        // A visible enemy gets a fresh (age 0) record, which is not shown until it leaves sight.
        private void SpotEnemies()
        {
            foreach (ICombatTarget enemy in _sources.Current)
            {
                if (enemy != null && enemy.IsAlive && _sight.IsVisible(enemy.Position))
                {
                    _lastSeen[enemy] = new LastKnownMarker(enemy.Position);
                }
            }
        }

        private void ForgetStale()
        {
            ICombatTarget[] stale = _lastSeen
                .Where(pair => pair.Value.AgeSeconds > _settings.LastKnownMarkerSeconds
                    || (pair.Value.AgeSeconds > 0f && _sight.IsVisible(pair.Value.Position)))
                .Select(pair => pair.Key)
                .ToArray();
            foreach (ICombatTarget enemy in stale)
            {
                _lastSeen.Remove(enemy);
            }
        }
    }
}

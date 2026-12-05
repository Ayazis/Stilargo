using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Intel;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// What the rival knows about the player, from its own fog of war only. A player unit is remembered where it
    /// was last seen for a while, and forgotten sooner when the rival looks at that spot and it is gone. A house is
    /// known once the rival has seen its door; who owns a known house is read off it, like a flag on the roof.
    /// </summary>
    public sealed class RivalIntel
    {
        private readonly IReadOnlyList<ICombatTarget> _playerUnits;
        private readonly IVisibilityQuery _sight;
        private float _memorySeconds;
        private readonly Dictionary<ICombatTarget, Sighting> _sightings = new Dictionary<ICombatTarget, Sighting>();
        private readonly Dictionary<ICombatTarget, Sighting> _mutantSightings = new Dictionary<ICombatTarget, Sighting>();
        private IReadOnlyList<ICombatTarget> _mutants = Array.Empty<ICombatTarget>();
        private readonly HashSet<ClaimedHouse> _seenHouses = new HashSet<ClaimedHouse>();
        private readonly List<ICombatTarget> _forgotten = new List<ICombatTarget>();
        private readonly List<ClaimedHouse> _observedHouses = new List<ClaimedHouse>();
        private OwnershipIntel _ownership;

        /// <param name="playerUnits">Live list of the player's units.</param>
        /// <param name="sight">The rival's fog of war.</param>
        /// <param name="memorySeconds">How long a unit that went out of sight is still believed to be where it was.</param>
        public RivalIntel(IReadOnlyList<ICombatTarget> playerUnits, IVisibilityQuery sight, float memorySeconds)
        {
            _playerUnits = playerUnits ?? throw new ArgumentNullException(nameof(playerUnits));
            _sight = sight ?? throw new ArgumentNullException(nameof(sight));
            UseMemory(memorySeconds);
        }

        /// <summary>
        /// Makes house knowledge follow the ownership rules: a house counts as known once the rival made out its owner
        /// (close look or scout), and that owner is believed until it looks again.
        /// </summary>
        public RivalIntel UseOwnership(OwnershipIntel ownership)
        {
            _ownership = ownership ?? throw new ArgumentNullException(nameof(ownership));
            return this;
        }

        /// <summary>Lets the rival remember mutants it sees the same way as player units, so it can steer clear of them.</summary>
        public RivalIntel WatchMutants(IReadOnlyList<ICombatTarget> mutants)
        {
            _mutants = mutants ?? throw new ArgumentNullException(nameof(mutants));
            return this;
        }

        /// <summary>Changes how long an enemy that went out of sight is remembered, e.g. for another difficulty.</summary>
        public void UseMemory(float memorySeconds)
        {
            if (!(memorySeconds > 0f) || float.IsInfinity(memorySeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(memorySeconds), memorySeconds, "Memory must be positive and finite.");
            }

            _memorySeconds = memorySeconds;
        }

        /// <summary>How many player units the rival believes are alive somewhere it has seen them.</summary>
        public int KnownUnitCount => _sightings.Count;

        /// <summary>Where each remembered player unit was last seen.</summary>
        public IEnumerable<Vector3> KnownUnitPositions => _sightings.Values.Select(sighting => sighting.Position);

        public void Observe(float deltaSeconds, IReadOnlyList<ClaimedHouse> houses)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            if (houses == null)
            {
                throw new ArgumentNullException(nameof(houses));
            }

            _observedHouses.Clear();
            _observedHouses.AddRange(houses);
            AgeSightings(_sightings, deltaSeconds);
            AgeSightings(_mutantSightings, deltaSeconds);
            Spot(_playerUnits, _sightings);
            Spot(_mutants, _mutantSightings);
            ForgetStaleSightings(_sightings);
            ForgetStaleSightings(_mutantSightings);
            SpotHouses(houses);
        }

        /// <summary>Remembered player units within <paramref name="radiusMetres"/> of the point.</summary>
        public int CountNear(Vector3 point, float radiusMetres)
        {
            return _sightings.Values.Count(sighting => GroundDistance.Between(sighting.Position, point) <= radiusMetres);
        }

        /// <summary>How many mutants the rival remembers seeing recently.</summary>
        public int KnownMutantCount => _mutantSightings.Count;

        /// <summary>Remembered mutants within <paramref name="radiusMetres"/> of the point.</summary>
        public int CountMutantsNear(Vector3 point, float radiusMetres)
        {
            return _mutantSightings.Values.Count(sighting => GroundDistance.Between(sighting.Position, point) <= radiusMetres);
        }

        public bool HasSeen(ClaimedHouse house)
        {
            if (_ownership != null)
            {
                return house != null && _ownership.TryGetKnownOwner(house.Building, out _);
            }

            return _seenHouses.Contains(house);
        }

        /// <summary>Houses the rival believes the team owns standing: seen, or with ownership rules, made out.</summary>
        public IEnumerable<ClaimedHouse> KnownHousesOf(Team team)
        {
            if (_ownership != null)
            {
                return _observedHouses.Where(house => _ownership.TryGetKnownOwner(house.Building, out KnownOwner owner) && owner.IsOwnedBy(team));
            }

            return _seenHouses.Where(house => house.IsAlive && house.IsOwnedBy(team));
        }

        private static void AgeSightings(Dictionary<ICombatTarget, Sighting> sightings, float deltaSeconds)
        {
            foreach (Sighting sighting in sightings.Values)
            {
                sighting.AgeSeconds += deltaSeconds;
            }
        }

        // Index loops and reused sightings: this runs every frame and should not allocate.
        private void Spot(IReadOnlyList<ICombatTarget> sources, Dictionary<ICombatTarget, Sighting> sightings)
        {
            for (int i = 0; i < sources.Count; i++)
            {
                ICombatTarget unit = sources[i];
                if (unit != null && unit.IsAlive && _sight.IsVisible(unit.Position))
                {
                    Renew(sightings, unit);
                }
            }
        }

        private static void Renew(Dictionary<ICombatTarget, Sighting> sightings, ICombatTarget unit)
        {
            if (sightings.TryGetValue(unit, out Sighting sighting))
            {
                sighting.Position = unit.Position;
                sighting.AgeSeconds = 0f;
                return;
            }

            sightings[unit] = new Sighting(unit.Position);
        }

        // A sighting goes when the unit died, when it is old, or when the rival sees the spot and the unit is not there.
        private void ForgetStaleSightings(Dictionary<ICombatTarget, Sighting> sightings)
        {
            _forgotten.Clear();
            foreach (KeyValuePair<ICombatTarget, Sighting> pair in sightings)
            {
                Sighting sighting = pair.Value;
                bool isGoneFromView = sighting.AgeSeconds > 0f && _sight.IsVisible(sighting.Position);
                if (!pair.Key.IsAlive || sighting.AgeSeconds > _memorySeconds || isGoneFromView)
                {
                    _forgotten.Add(pair.Key);
                }
            }

            foreach (ICombatTarget unit in _forgotten)
            {
                sightings.Remove(unit);
            }
        }

        private void SpotHouses(IReadOnlyList<ClaimedHouse> houses)
        {
            for (int i = 0; i < houses.Count; i++)
            {
                ClaimedHouse house = houses[i];
                if (!_seenHouses.Contains(house) && _sight.IsVisible(house.Position))
                {
                    _seenHouses.Add(house);
                }
            }
        }

        private sealed class Sighting
        {
            public Sighting(Vector3 position)
            {
                Position = position;
            }

            public Vector3 Position { get; set; }

            public float AgeSeconds { get; set; }
        }
    }
}

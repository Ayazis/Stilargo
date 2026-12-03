using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Finds random street points on the NavMesh inside the map, away from every living soldier.
    /// Only points at ground level count, so mutants never appear on roofs or inside buildings.
    /// </summary>
    public sealed class NavMeshSpawnArea : IMutantSpawnArea
    {
        private const int MaxAttempts = 30;
        // Small enough that a sample in a building footprint does not snap out to the street or up to a roof.
        private const float SampleRadiusMetres = 1f;
        private const float MaxGroundHeightMetres = 0.5f;

        private readonly Bounds _mapBounds;
        private readonly IReadOnlyList<ICombatTarget> _humans;
        private readonly float _minDistanceFromHumansMetres;

        public NavMeshSpawnArea(Bounds mapBounds, IReadOnlyList<ICombatTarget> humans, float minDistanceFromHumansMetres)
        {
            if (!(minDistanceFromHumansMetres >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(minDistanceFromHumansMetres), minDistanceFromHumansMetres, "Distance must not be negative.");
            }

            _mapBounds = mapBounds;
            _humans = humans ?? throw new ArgumentNullException(nameof(humans));
            _minDistanceFromHumansMetres = minDistanceFromHumansMetres;
        }

        public bool TryFindSpawnPoint(out Vector3 point)
        {
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                if (TrySampleStreet(out point) && IsFarFromHumans(point))
                {
                    return true;
                }
            }

            point = Vector3.zero;
            return false;
        }

        private bool TrySampleStreet(out Vector3 point)
        {
            float groundHeight = _mapBounds.min.y;
            Vector3 candidate = new Vector3(
                UnityEngine.Random.Range(_mapBounds.min.x, _mapBounds.max.x),
                groundHeight,
                UnityEngine.Random.Range(_mapBounds.min.z, _mapBounds.max.z));
            point = candidate;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, SampleRadiusMetres, NavMesh.AllAreas))
            {
                return false;
            }

            point = hit.position;
            return hit.position.y - groundHeight <= MaxGroundHeightMetres;
        }

        private bool IsFarFromHumans(Vector3 point)
        {
            System.Numerics.Vector3 spot = point.ToNumerics();
            foreach (ICombatTarget human in _humans)
            {
                if (human != null && human.IsAlive && GroundDistance.Between(spot, human.Position) < _minDistanceFromHumansMetres)
                {
                    return false;
                }
            }

            return true;
        }
    }
}

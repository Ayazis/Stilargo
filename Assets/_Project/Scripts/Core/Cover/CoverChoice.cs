using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Cover
{
    /// <summary>
    /// Picks cover for a unit under fire: a free point that faces the shooter, with the best protection, nearest first.
    /// Assault skill widens the search and makes it quicker.
    /// </summary>
    public sealed class CoverChoice
    {
        private const float DegreesToRadians = (float)(Math.PI / 180.0);

        private readonly SuppressionSettings _settings;
        private readonly float _flankCosine;

        public CoverChoice(SuppressionSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _flankCosine = (float)Math.Cos(settings.FlankAngleDegrees * DegreesToRadians);
        }

        public float SearchRadiusFor(int assaultLevel)
        {
            return _settings.CoverSearchRadiusMetres + (RequireLevel(assaultLevel) * _settings.CoverSearchRadiusMetresPerAssaultLevel);
        }

        public float SearchSecondsFor(int assaultLevel)
        {
            float seconds = _settings.CoverSearchSeconds - (RequireLevel(assaultLevel) * _settings.CoverSearchSecondsReductionPerAssaultLevel);
            return Math.Max(_settings.MinCoverSearchSeconds, seconds);
        }

        /// <summary>True when the shooter is too far to the side of (or behind) the way the cover faces.</summary>
        public bool IsFlanked(CoverPoint point, Vector3 threat)
        {
            if (point == null)
            {
                throw new ArgumentNullException(nameof(point));
            }

            var toThreat = new Vector3(threat.X - point.Position.X, 0f, threat.Z - point.Position.Z);
            if (toThreat.LengthSquared() <= 0f)
            {
                return false;
            }

            return Vector3.Dot(point.Normal, Vector3.Normalize(toThreat)) < _flankCosine;
        }

        /// <param name="nearestFirst">Candidates sorted nearest first, as <see cref="CoverMap.PointsNear"/> returns them.</param>
        /// <param name="isFree">Whether nobody else holds the point.</param>
        /// <returns>The chosen point, or null when no free point faces the threat.</returns>
        public CoverPoint Choose(IReadOnlyList<CoverPoint> nearestFirst, Vector3 threat, Func<CoverPoint, bool> isFree)
        {
            if (nearestFirst == null)
            {
                throw new ArgumentNullException(nameof(nearestFirst));
            }

            if (isFree == null)
            {
                throw new ArgumentNullException(nameof(isFree));
            }

            CoverPoint best = null;
            foreach (CoverPoint candidate in nearestFirst)
            {
                if (!isFree(candidate) || IsFlanked(candidate, threat))
                {
                    continue;
                }

                // Strictly better only, so among equals the nearest one wins.
                if (best == null || candidate.Protection.HitChanceMultiplier < best.Protection.HitChanceMultiplier)
                {
                    best = candidate;
                }
            }

            return best;
        }

        private static int RequireLevel(int level)
        {
            if (level < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Skill level must not be negative.");
            }

            return level;
        }
    }
}

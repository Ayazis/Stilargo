using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>
    /// How much storytelling detail the town gets, loaded from <c>StreetDetail.json</c>: grime on building fronts,
    /// wear on the streets, clutter by the houses and smoking chimneys. Shares are chances between 0 and 1.
    /// </summary>
    public sealed class StreetDetailSettings
    {
        public const float DefaultWallGrimeShare = 0.7f;
        public const float DefaultPuddleChancePerRoadCell = 0.08f;
        public const float DefaultStainChancePerRoadCell = 0.12f;
        public const float DefaultMossChancePerRoadCell = 0.06f;
        public const float DefaultMinGroundDecalMetres = 1.2f;
        public const float DefaultMaxGroundDecalMetres = 3f;
        public const float DefaultClutterChancePerHouse = 0.45f;
        public const float DefaultClutterOffsetMetres = 0.8f;
        public const float DefaultChimneySmokeShare = 0.25f;
        public const float DefaultWallFootReachMetres = 0.7f;

        private List<string> _clutterKinds = new List<string>();

        public bool IsEnabled { get; private set; } = true;

        public float WallGrimeShare { get; private set; } = DefaultWallGrimeShare;

        public float PuddleChancePerRoadCell { get; private set; } = DefaultPuddleChancePerRoadCell;

        public float StainChancePerRoadCell { get; private set; } = DefaultStainChancePerRoadCell;

        public float MossChancePerRoadCell { get; private set; } = DefaultMossChancePerRoadCell;

        public float MinGroundDecalMetres { get; private set; } = DefaultMinGroundDecalMetres;

        public float MaxGroundDecalMetres { get; private set; } = DefaultMaxGroundDecalMetres;

        public float ClutterChancePerHouse { get; private set; } = DefaultClutterChancePerHouse;

        /// <summary>How far in front of the plot edge clutter stands, on the pavement.</summary>
        public float ClutterOffsetMetres { get; private set; } = DefaultClutterOffsetMetres;

        /// <summary>Prop kind names (e.g. "BarrelGroup") clutter is picked from; empty places no clutter.</summary>
        public IReadOnlyList<string> ClutterKinds => _clutterKinds;

        public float ChimneySmokeShare { get; private set; } = DefaultChimneySmokeShare;

        /// <summary>How far dirt and moss spread over the ground from the foot of a wall; 0 places none.</summary>
        public float WallFootReachMetres { get; private set; } = DefaultWallFootReachMetres;

        public StreetDetailSettings Disabled()
        {
            IsEnabled = false;
            return this;
        }

        public StreetDetailSettings WithWallGrime(float share)
        {
            WallGrimeShare = RequireChance(share, nameof(share));
            return this;
        }

        public StreetDetailSettings WithGroundDecalChances(float puddle, float stain, float moss)
        {
            PuddleChancePerRoadCell = RequireChance(puddle, nameof(puddle));
            StainChancePerRoadCell = RequireChance(stain, nameof(stain));
            MossChancePerRoadCell = RequireChance(moss, nameof(moss));
            return this;
        }

        public StreetDetailSettings WithGroundDecalSize(float minMetres, float maxMetres)
        {
            if (!(minMetres > 0f) || !(maxMetres >= minMetres) || float.IsInfinity(maxMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(maxMetres), maxMetres, "Sizes must be positive with max at least min.");
            }

            MinGroundDecalMetres = minMetres;
            MaxGroundDecalMetres = maxMetres;
            return this;
        }

        public StreetDetailSettings WithClutter(float chancePerHouse, float offsetMetres, IEnumerable<string> kinds)
        {
            ClutterChancePerHouse = RequireChance(chancePerHouse, nameof(chancePerHouse));
            if (!(offsetMetres >= 0f) || float.IsInfinity(offsetMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(offsetMetres), offsetMetres, "Must be zero or a positive number.");
            }

            ClutterOffsetMetres = offsetMetres;
            _clutterKinds = (kinds ?? throw new ArgumentNullException(nameof(kinds))).ToList();
            if (_clutterKinds.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("Clutter kind names must not be empty.", nameof(kinds));
            }

            return this;
        }

        public StreetDetailSettings WithChimneySmoke(float share)
        {
            ChimneySmokeShare = RequireChance(share, nameof(share));
            return this;
        }

        public StreetDetailSettings WithWallFoot(float reachMetres)
        {
            if (!(reachMetres >= 0f) || float.IsInfinity(reachMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(reachMetres), reachMetres, "Must be zero (none) or a positive number.");
            }

            WallFootReachMetres = reachMetres;
            return this;
        }

        private static float RequireChance(float value, string name)
        {
            if (!(value >= 0f) || value > 1f)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be between 0 and 1.");
            }

            return value;
        }
    }
}

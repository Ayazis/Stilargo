using System;

namespace Stilargo.Core.City.Growth
{
    /// <summary>
    /// How the town's open plots and streets have grown over in a century without people, loaded from
    /// <c>Woodland.json</c>. Woods stand on plots and streets stay open, so every street still reads from the RTS camera.
    /// </summary>
    public sealed class WoodlandSettings
    {
        public const bool DefaultIsEnabled = true;
        public const float DefaultTreeSpacingMetres = 6.5f;
        public const float DefaultMaxCrownShare = 0.5f;
        public const float DefaultGladeShare = 0.35f;
        public const float DefaultGladeSizeMetres = 24f;
        public const float DefaultSquareEdgeMetres = 6f;
        public const float DefaultStreetTreeSpacingMetres = 24f;
        public const float DefaultJunctionClearanceMetres = 6f;
        public const float DefaultLampClearanceMetres = 2.5f;
        public const float DefaultDoorClearanceMetres = 4f;
        public const float DefaultEntryClearanceMetres = 10f;
        public const float DefaultSeeThroughRadiusMetres = 2.5f;

        public bool IsEnabled { get; private set; } = DefaultIsEnabled;

        /// <summary>Distance between the spots a tree may take on a plot.</summary>
        public float TreeSpacingMetres { get; private set; } = DefaultTreeSpacingMetres;

        /// <summary>The largest share of a plot that crowns may cover, planted trees included.</summary>
        public float MaxCrownShare { get; private set; } = DefaultMaxCrownShare;

        /// <summary>The share of the open ground that stays a glade without trees.</summary>
        public float GladeShare { get; private set; } = DefaultGladeShare;

        public float GladeSizeMetres { get; private set; } = DefaultGladeSizeMetres;

        /// <summary>On a square, trees stand only this close to its edge.</summary>
        public float SquareEdgeMetres { get; private set; } = DefaultSquareEdgeMetres;

        /// <summary>Distance between trees along the one side of a street that has them.</summary>
        public float StreetTreeSpacingMetres { get; private set; } = DefaultStreetTreeSpacingMetres;

        public float JunctionClearanceMetres { get; private set; } = DefaultJunctionClearanceMetres;

        /// <summary>From a lamp to the nearest leaf, not to the trunk.</summary>
        public float LampClearanceMetres { get; private set; } = DefaultLampClearanceMetres;

        public float DoorClearanceMetres { get; private set; } = DefaultDoorClearanceMetres;

        /// <summary>Round the places where soldiers come in and the houses they walk into.</summary>
        public float EntryClearanceMetres { get; private set; } = DefaultEntryClearanceMetres;

        /// <summary>Leaves this close to the line of sight to a visible unit dissolve.</summary>
        public float SeeThroughRadiusMetres { get; private set; } = DefaultSeeThroughRadiusMetres;

        public WoodlandSettings WithSeeThroughCrowns(float radiusMetres)
        {
            SeeThroughRadiusMetres = RequirePositive(radiusMetres, nameof(radiusMetres));
            return this;
        }

        public WoodlandSettings Enabled(bool isEnabled)
        {
            IsEnabled = isEnabled;
            return this;
        }

        public WoodlandSettings WithTrees(float spacingMetres, float maxCrownShare)
        {
            TreeSpacingMetres = RequirePositive(spacingMetres, nameof(spacingMetres));
            MaxCrownShare = RequireShare(maxCrownShare, nameof(maxCrownShare));
            return this;
        }

        public WoodlandSettings WithGlades(float share, float sizeMetres)
        {
            GladeShare = RequireShare(share, nameof(share));
            GladeSizeMetres = RequirePositive(sizeMetres, nameof(sizeMetres));
            return this;
        }

        public WoodlandSettings WithSquares(float edgeMetres)
        {
            SquareEdgeMetres = RequirePositive(edgeMetres, nameof(edgeMetres));
            return this;
        }

        public WoodlandSettings WithStreets(float treeSpacingMetres, float junctionClearanceMetres)
        {
            StreetTreeSpacingMetres = RequirePositive(treeSpacingMetres, nameof(treeSpacingMetres));
            JunctionClearanceMetres = RequireNotNegative(junctionClearanceMetres, nameof(junctionClearanceMetres));
            return this;
        }

        public WoodlandSettings KeepingClear(float lampMetres, float doorMetres, float entryMetres)
        {
            LampClearanceMetres = RequireNotNegative(lampMetres, nameof(lampMetres));
            DoorClearanceMetres = RequireNotNegative(doorMetres, nameof(doorMetres));
            EntryClearanceMetres = RequireNotNegative(entryMetres, nameof(entryMetres));
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
        }

        private static float RequireNotNegative(float value, string name)
        {
            return value >= 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be zero or more.");
        }

        private static float RequireShare(float value, string name)
        {
            return value >= 0f && value <= 1f ? value : throw new ArgumentOutOfRangeException(name, value, "Must be between 0 and 1.");
        }
    }
}

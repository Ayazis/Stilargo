using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City.Remains
{
    /// <summary>Models that turn up in the same sort of place, equally often (a model named twice, twice as often).</summary>
    public sealed class RemainsGroup
    {
        public RemainsGroup(string name, RemainsPlace place, IEnumerable<string> models)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A group of remains needs a name.", nameof(name));
            }

            Name = name;
            Place = place;
            Models = (models ?? throw new ArgumentNullException(nameof(models))).ToArray();
            if (Models.Count == 0 || Models.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException($"Group '{name}' needs at least one model, and none may be empty.", nameof(models));
            }
        }

        public string Name { get; }

        public RemainsPlace Place { get; }

        public IReadOnlyList<string> Models { get; }

        /// <summary>Chance (0-1) that a cell along a house front, a street's side or the canal, or a cell of open ground, gets one.</summary>
        public float ChancePerSpot { get; private set; }

        /// <summary>How far from the plot's edge it lies; not used on open ground.</summary>
        public float OffsetMetres { get; private set; }

        /// <summary>How far apart two of this group lie at least.</summary>
        public float SpacingMetres { get; private set; }

        /// <summary>The room one takes up, from its middle: no other group's remains reach into it.</summary>
        public float RadiusMetres { get; private set; }

        /// <summary>Whether units must walk round it.</summary>
        public bool IsBlocking { get; private set; }

        public RemainsGroup Strewn(float chancePerSpot, float offsetMetres, float spacingMetres)
        {
            Share.Require(chancePerSpot, nameof(chancePerSpot));
            ChancePerSpot = chancePerSpot;
            OffsetMetres = RequireDistance(offsetMetres, nameof(offsetMetres));
            SpacingMetres = RequireDistance(spacingMetres, nameof(spacingMetres));
            return this;
        }

        /// <summary>The length of the longest one; beside a street, that much of it must run straight. 0 for short things.</summary>
        public float LengthMetres { get; private set; }

        /// <summary>The open ground it belongs on, such as fields; empty for any.</summary>
        public IReadOnlyCollection<PlotUse> Uses { get; private set; } = Array.Empty<PlotUse>();

        public RemainsGroup AsLongAs(float lengthMetres)
        {
            LengthMetres = RequireDistance(lengthMetres, nameof(lengthMetres));
            return this;
        }

        public RemainsGroup OnlyOn(IEnumerable<PlotUse> uses)
        {
            Uses = (uses ?? throw new ArgumentNullException(nameof(uses))).ToArray();
            return this;
        }

        public RemainsGroup TakingUp(float radiusMetres)
        {
            RadiusMetres = RequireDistance(radiusMetres, nameof(radiusMetres));
            return this;
        }

        /// <summary>How far one of this group must be from one of <paramref name="other"/>.</summary>
        public float DistanceFrom(RemainsGroup other)
        {
            return ReferenceEquals(this, other) ? SpacingMetres : RadiusMetres + other.RadiusMetres;
        }

        public RemainsGroup Blocking(bool isBlocking)
        {
            IsBlocking = isBlocking;
            return this;
        }

        private static float RequireDistance(float metres, string name)
        {
            if (!(metres >= 0f) || float.IsInfinity(metres))
            {
                throw new ArgumentOutOfRangeException(name, metres, "Must be zero or a positive number.");
            }

            return metres;
        }
    }
}

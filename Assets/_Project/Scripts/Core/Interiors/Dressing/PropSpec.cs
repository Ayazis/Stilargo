using System;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>One kind of prop that dresses a room: its size and how it may stand. The model is found by <see cref="Id"/>.</summary>
    public sealed class PropSpec
    {
        public PropSpec(string id, float widthMetres, float depthMetres, float heightMetres)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A prop needs an id.", nameof(id));
            }

            Id = id;
            WidthMetres = RequirePositive(widthMetres, nameof(widthMetres));
            DepthMetres = RequirePositive(depthMetres, nameof(depthMetres));
            HeightMetres = RequirePositive(heightMetres, nameof(heightMetres));
        }

        public string Id { get; }

        /// <summary>Size along the wall.</summary>
        public float WidthMetres { get; }

        /// <summary>Size out from the wall.</summary>
        public float DepthMetres { get; }

        public float HeightMetres { get; }

        public PropPlace Place { get; private set; } = PropPlace.Wall;

        /// <summary>Solid props block walking, so they keep a passage from each other; the rest is only looked at.</summary>
        public bool IsSolid { get; private set; }

        /// <summary>Stains and dirt lie on the surfaces, so other props may stand on them.</summary>
        public bool IsStain { get; private set; }

        public PropSpec At(PropPlace place)
        {
            Place = place;
            return this;
        }

        public PropSpec Solid()
        {
            IsSolid = true;
            return this;
        }

        public PropSpec Stain()
        {
            IsStain = true;
            return this;
        }

        private float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, $"Prop '{Id}': must be a positive number.");
            }

            return value;
        }
    }
}

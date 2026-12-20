using System;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// How big a label pinned to a world point is drawn: full size at the reference camera distance, smaller as the
    /// camera pulls away and larger as it zooms in, within limits so it stays readable and never fills the screen.
    /// </summary>
    public sealed class WorldLabelScale
    {
        public const float DefaultReferenceDistanceMetres = 15f;
        public const float DefaultMinScale = 0.35f;
        public const float DefaultMaxScale = 1.5f;

        public WorldLabelScale()
            : this(DefaultReferenceDistanceMetres, DefaultMinScale, DefaultMaxScale)
        {
        }

        public WorldLabelScale(float referenceDistanceMetres, float minScale, float maxScale)
        {
            if (!(referenceDistanceMetres > 0f) || float.IsInfinity(referenceDistanceMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(referenceDistanceMetres), referenceDistanceMetres, "Must be more than zero and finite.");
            }

            if (!(minScale > 0f) || !(maxScale >= minScale) || float.IsInfinity(maxScale))
            {
                throw new ArgumentOutOfRangeException(nameof(maxScale), maxScale, $"Need 0 < minScale ({minScale}) <= maxScale, finite.");
            }

            ReferenceDistanceMetres = referenceDistanceMetres;
            MinScale = minScale;
            MaxScale = maxScale;
        }

        public float ReferenceDistanceMetres { get; }
        public float MinScale { get; }
        public float MaxScale { get; }

        public float At(float cameraDistanceMetres)
        {
            if (!(cameraDistanceMetres > 0f))
            {
                return MaxScale;
            }

            return Math.Clamp(ReferenceDistanceMetres / cameraDistanceMetres, MinScale, MaxScale);
        }
    }
}

using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// How coarse a model may get at a distance. Unity picks a Mesh LOD by its error in pixels of the full screen, but
    /// an upscaler renders fewer, larger pixels, so the allowed error grows with them: detail smaller than a rendered
    /// pixel costs triangles in the picture and again in every shadow cascade, and never shows.
    /// </summary>
    public sealed class MeshDetail
    {
        public const float DefaultErrorPixels = 1f;

        private const float FullScalePercent = 100f;

        public MeshDetail(float errorPixels)
        {
            if (!(errorPixels > 0f) || float.IsInfinity(errorPixels))
            {
                throw new ArgumentOutOfRangeException(nameof(errorPixels), errorPixels, "The mesh detail error must be above zero pixels.");
            }

            ErrorPixels = errorPixels;
        }

        public static MeshDetail Default { get; } = new MeshDetail(DefaultErrorPixels);

        /// <summary>The error a model may have, in rendered pixels.</summary>
        public float ErrorPixels { get; }

        /// <summary>The same error in pixels of the full screen, which is what Unity's threshold counts in.</summary>
        public float ScreenErrorPixelsFor(UpscalingChoice upscaling)
        {
            if (upscaling == null)
            {
                throw new ArgumentNullException(nameof(upscaling));
            }

            return ErrorPixels * FullScalePercent / upscaling.EffectiveRenderScalePercent;
        }
    }
}

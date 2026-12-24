using UnityEngine;

namespace Stilargo.Editor.Rendering
{
    /// <summary>One layer of a layered material: a scan seen from above, its tint, tile size and shine.</summary>
    public sealed class SurfaceLayer
    {
        public SurfaceLayer(string textureSet, Color tint, float metresPerTile)
        {
            TextureSet = textureSet;
            Tint = tint;
            MetresPerTile = metresPerTile;
        }

        public string TextureSet { get; }

        public Color Tint { get; }

        public float MetresPerTile { get; }

        /// <summary>Smoothness of the scan's shiniest spot.</summary>
        public float MaxSmoothness { get; set; } = 1f;
    }
}

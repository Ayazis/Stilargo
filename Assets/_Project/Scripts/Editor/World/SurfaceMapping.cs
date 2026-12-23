namespace Stilargo.Editor.World
{
    /// <summary>How a textured <see cref="HouseMaterialLook"/> puts its texture set on the mesh.</summary>
    public enum SurfaceMapping
    {
        /// <summary>Triplanar in world space, for scaled boxes whose own UVs would stretch.</summary>
        Projected,

        /// <summary>Triplanar in the model's own space, for models without UVs that move, such as swaying trunks and swinging doors.</summary>
        ProjectedOnModel,

        /// <summary>Through UVs in metres, with parallax depth, for relief that must follow each face (roof tiles).</summary>
        MetricUvRelief,

        /// <summary>Through UVs in metres, for grain that must follow each board and for parts that move.</summary>
        MetricUv,

        /// <summary>Through the scan's own UVs, double-sided, for scanned foliage whose leaves are single sheets.</summary>
        ScannedFoliage,

        /// <summary>
        /// Through the leaf-card atlas UVs (<c>Tools/Art/make_leaf_cards.py</c>): alpha-clipped, double-sided and
        /// translucent, so tree crowns have a leafy outline and glow where the sun shines through.
        /// </summary>
        LeafCards,

        /// <summary>As <see cref="LeafCards"/>, with leaves that flutter by weights in the mesh's vertex colours.</summary>
        FlutteringLeafCards,

        /// <summary>
        /// Through the model's own unique UVs, once: a texture sheet baked for this one model (colour, normal, occlusion
        /// and smoothness), as <c>Tools/Art/house_bake.py</c> writes it.
        /// </summary>
        UniqueUv
    }
}

namespace Stilargo.Editor.Rendering
{
    /// <summary>What <c>Art/Shaders/WeatheredSurface.hlsl</c> paints over a surface, by its place in the world.</summary>
    public enum SurfaceWear
    {
        None,
        /// <summary>Damp and dirt at the foot of a wall.</summary>
        Foot,
        /// <summary>Lichen, and a wet green band at the waterline.</summary>
        Quay,
        /// <summary>Grit, mossy edges and puddles.</summary>
        Street,
        /// <summary>Canal ripples.</summary>
        Water,
        /// <summary>Some rooms lit behind the glass.</summary>
        Window,
        /// <summary>Lamp glass that burns in the evening.</summary>
        Lamp,
        /// <summary>Colour from the mesh's vertices.</summary>
        Grass
    }
}

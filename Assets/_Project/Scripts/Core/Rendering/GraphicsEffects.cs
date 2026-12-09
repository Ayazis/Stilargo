using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// The screen-space and lighting effects a player can switch off to gain frame rate. When one is on, the match's
    /// lighting preset and the volume profile still decide how it looks (a preset without volumetric fog keeps it off).
    /// </summary>
    [Flags]
    public enum GraphicsEffects
    {
        None = 0,
        BounceLight = 1 << 0,
        VolumetricFog = 1 << 1,
        ContactShadows = 1 << 2,
        AmbientOcclusion = 1 << 3,
        Reflections = 1 << 4,
        All = BounceLight | VolumetricFog | ContactShadows | AmbientOcclusion | Reflections
    }
}

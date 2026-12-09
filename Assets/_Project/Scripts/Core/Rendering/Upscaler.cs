namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// How a frame rendered below screen size is brought back up. <see cref="Off"/> renders at full size. Where the
    /// graphics card can't run DLSS, the game falls back to FSR 2.
    /// </summary>
    public enum Upscaler
    {
        Off,
        Fsr2,
        Dlss
    }
}

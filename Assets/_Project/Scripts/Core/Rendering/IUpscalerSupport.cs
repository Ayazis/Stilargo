namespace Stilargo.Core.Rendering
{
    /// <summary>Which upscalers this machine's graphics card can run. Asked live: the pipeline detects them once it renders.</summary>
    public interface IUpscalerSupport
    {
        bool IsSupported(Upscaler upscaler);
    }
}

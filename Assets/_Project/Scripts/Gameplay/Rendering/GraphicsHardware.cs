using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Reads what this machine offers the graphics menu: upscalers, screen sizes and the current display.</summary>
    public static class GraphicsHardware
    {
        public static GraphicsCapabilities Detect()
        {
            return new GraphicsCapabilities(new HdrpUpscalerSupport(), ScreenSizes(), CurrentDisplay());
        }

        private static IReadOnlyList<ScreenSize> ScreenSizes()
        {
            List<ScreenSize> sizes = Screen.resolutions
                .Select(resolution => new ScreenSize(resolution.width, resolution.height))
                .Distinct()
                .OrderByDescending(size => size.Width * size.Height)
                .ToList();
            if (sizes.Count == 0)
            {
                sizes.Add(CurrentSize());
            }

            return sizes;
        }

        private static DisplayChoice CurrentDisplay()
        {
            return new DisplayChoice(CurrentSize(), DisplayApplier.ModeOf(Screen.fullScreenMode), CurrentFrameRateLimit());
        }

        private static ScreenSize CurrentSize()
        {
            return new ScreenSize(Screen.width, Screen.height);
        }

        private static FrameRateLimit CurrentFrameRateLimit()
        {
            if (QualitySettings.vSyncCount > 0)
            {
                return FrameRateLimit.VSync;
            }

            return Application.targetFrameRate > 0 ? FrameRateLimit.Capped(Application.targetFrameRate) : FrameRateLimit.Unlimited;
        }
    }
}

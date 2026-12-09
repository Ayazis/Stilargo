using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Sets the window's resolution and mode, vsync and the frame-rate cap.</summary>
    public static class DisplayApplier
    {
        private const int VSyncEveryRefresh = 1;
        private const int NoVSync = 0;
        private const int PlatformDefaultFrameRate = -1;

        public static void Apply(DisplayChoice display)
        {
            if (display == null)
            {
                throw new ArgumentNullException(nameof(display));
            }

            Screen.SetResolution(display.Size.Width, display.Size.Height, FullScreenModeOf(display.Mode));
            FrameRateLimit limit = display.FrameRateLimit;
            QualitySettings.vSyncCount = limit.IsVSync ? VSyncEveryRefresh : NoVSync;
            Application.targetFrameRate = limit.IsCapped ? limit.CapFramesPerSecond : PlatformDefaultFrameRate;
        }

        public static WindowMode ModeOf(FullScreenMode mode)
        {
            switch (mode)
            {
                case FullScreenMode.ExclusiveFullScreen:
                    return WindowMode.Fullscreen;
                case FullScreenMode.Windowed:
                    return WindowMode.Windowed;
                default:
                    return WindowMode.Borderless;
            }
        }

        private static FullScreenMode FullScreenModeOf(WindowMode mode)
        {
            switch (mode)
            {
                case WindowMode.Fullscreen:
                    return FullScreenMode.ExclusiveFullScreen;
                case WindowMode.Windowed:
                    return FullScreenMode.Windowed;
                case WindowMode.Borderless:
                    return FullScreenMode.FullScreenWindow;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown window mode.");
            }
        }
    }
}

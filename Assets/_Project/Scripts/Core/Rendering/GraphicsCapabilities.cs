using System;
using System.Collections.Generic;

namespace Stilargo.Core.Rendering
{
    /// <summary>What this machine offers the graphics menu: upscalers, screen sizes and the display it started with.</summary>
    public sealed class GraphicsCapabilities
    {
        public GraphicsCapabilities(IUpscalerSupport upscalers, IReadOnlyList<ScreenSize> screenSizes, DisplayChoice startingDisplay)
        {
            Upscalers = upscalers ?? throw new ArgumentNullException(nameof(upscalers));
            if (screenSizes == null || screenSizes.Count == 0)
            {
                throw new ArgumentException("List at least one screen size.", nameof(screenSizes));
            }

            ScreenSizes = screenSizes;
            StartingDisplay = startingDisplay ?? throw new ArgumentNullException(nameof(startingDisplay));
        }

        public IUpscalerSupport Upscalers { get; }

        /// <summary>The resolutions the screen supports, largest first.</summary>
        public IReadOnlyList<ScreenSize> ScreenSizes { get; }

        /// <summary>The display as the game found it, used until the player saves their own.</summary>
        public DisplayChoice StartingDisplay { get; }

        /// <summary>The upscaler that actually runs for a choice: DLSS falls back to FSR 2, FSR 2 to none.</summary>
        public Upscaler Resolve(Upscaler wanted)
        {
            if (wanted == Upscaler.Dlss && !Upscalers.IsSupported(Upscaler.Dlss))
            {
                return Resolve(Upscaler.Fsr2);
            }

            if (wanted == Upscaler.Fsr2 && !Upscalers.IsSupported(Upscaler.Fsr2))
            {
                return Upscaler.Off;
            }

            return wanted;
        }
    }
}

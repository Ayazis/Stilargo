using System;
using System.Collections.Generic;
using System.Globalization;

namespace Stilargo.Core.Rendering
{
    /// <summary>What paces the frames: the monitor's refresh (vsync), a frames-per-second cap or nothing.</summary>
    public sealed class FrameRateLimit : IEquatable<FrameRateLimit>
    {
        private const string VSyncKey = "vsync";
        private const string UnlimitedKey = "unlimited";
        private const int NoCap = 0;

        private FrameRateLimit(bool isVSync, int capFramesPerSecond)
        {
            IsVSync = isVSync;
            CapFramesPerSecond = capFramesPerSecond;
        }

        public static FrameRateLimit VSync { get; } = new FrameRateLimit(true, NoCap);

        public static FrameRateLimit Unlimited { get; } = new FrameRateLimit(false, NoCap);

        /// <summary>The limits the graphics menu steps through.</summary>
        public static IReadOnlyList<FrameRateLimit> Steps { get; } = new[]
        {
            VSync, Capped(30), Capped(60), Capped(120), Capped(144), Unlimited
        };

        public bool IsVSync { get; }

        /// <summary>The cap in frames per second; 0 when there is none.</summary>
        public int CapFramesPerSecond { get; }

        public bool IsCapped => CapFramesPerSecond != NoCap;

        /// <summary>"vsync", "unlimited" or the cap as a number: how the limit is written in settings files.</summary>
        public string Key => IsVSync ? VSyncKey : IsCapped ? CapFramesPerSecond.ToString(CultureInfo.InvariantCulture) : UnlimitedKey;

        public static FrameRateLimit Capped(int framesPerSecond)
        {
            if (framesPerSecond <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(framesPerSecond), framesPerSecond, "A frame-rate cap must be positive.");
            }

            return new FrameRateLimit(false, framesPerSecond);
        }

        public static FrameRateLimit FromKey(string key)
        {
            if (key == VSyncKey)
            {
                return VSync;
            }

            if (key == UnlimitedKey)
            {
                return Unlimited;
            }

            if (int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cap) && cap > 0)
            {
                return Capped(cap);
            }

            throw new ArgumentException($"'{key}' is not a frame-rate limit; use '{VSyncKey}', '{UnlimitedKey}' or a number of frames per second.", nameof(key));
        }

        public bool Equals(FrameRateLimit other)
        {
            return other != null && IsVSync == other.IsVSync && CapFramesPerSecond == other.CapFramesPerSecond;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as FrameRateLimit);
        }

        public override int GetHashCode()
        {
            return IsVSync ? -1 : CapFramesPerSecond;
        }
    }
}

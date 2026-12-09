using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>The window's resolution, how it fills the screen and how frames are paced.</summary>
    public sealed class DisplayChoice : IEquatable<DisplayChoice>
    {
        public DisplayChoice(ScreenSize size, WindowMode mode, FrameRateLimit frameRateLimit)
        {
            Size = size ?? throw new ArgumentNullException(nameof(size));
            Mode = mode;
            FrameRateLimit = frameRateLimit ?? throw new ArgumentNullException(nameof(frameRateLimit));
        }

        public ScreenSize Size { get; }

        public WindowMode Mode { get; }

        public FrameRateLimit FrameRateLimit { get; }

        public DisplayChoice WithSize(ScreenSize size)
        {
            return new DisplayChoice(size, Mode, FrameRateLimit);
        }

        public DisplayChoice WithMode(WindowMode mode)
        {
            return new DisplayChoice(Size, mode, FrameRateLimit);
        }

        public DisplayChoice WithFrameRateLimit(FrameRateLimit frameRateLimit)
        {
            return new DisplayChoice(Size, Mode, frameRateLimit);
        }

        public bool Equals(DisplayChoice other)
        {
            return other != null && Size.Equals(other.Size) && Mode == other.Mode && FrameRateLimit.Equals(other.FrameRateLimit);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as DisplayChoice);
        }

        public override int GetHashCode()
        {
            return (Size.GetHashCode() * 397) ^ ((int)Mode * 31) ^ FrameRateLimit.GetHashCode();
        }
    }
}

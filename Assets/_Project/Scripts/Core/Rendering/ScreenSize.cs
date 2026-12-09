using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>A screen resolution in pixels.</summary>
    public sealed class ScreenSize : IEquatable<ScreenSize>
    {
        public ScreenSize(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(width <= 0 ? nameof(width) : nameof(height), "A screen size must be positive.");
            }

            Width = width;
            Height = height;
        }

        public int Width { get; }

        public int Height { get; }

        public bool Equals(ScreenSize other)
        {
            return other != null && Width == other.Width && Height == other.Height;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as ScreenSize);
        }

        public override int GetHashCode()
        {
            return (Width * 397) ^ Height;
        }

        public override string ToString()
        {
            return $"{Width} × {Height}";
        }
    }
}

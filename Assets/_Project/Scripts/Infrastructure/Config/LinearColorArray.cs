using System;
using Stilargo.Core.Rendering;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>A linear colour written in JSON as <c>[r, g, b]</c>.</summary>
    internal static class LinearColorArray
    {
        private const int ChannelCount = 3;

        public static float[] Of(LinearColor color)
        {
            return new[] { color.R, color.G, color.B };
        }

        public static LinearColor ToColor(float[] channels, string key)
        {
            if (channels == null || channels.Length != ChannelCount)
            {
                throw new ArgumentException($"'{key}' must be an [r, g, b] array of three numbers between 0 and 1.", key);
            }

            return new LinearColor(channels[0], channels[1], channels[2]);
        }
    }
}

using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>A named set of quality settings (Low, Medium, High, Ultra) from <c>Graphics.json</c>.</summary>
    public sealed class GraphicsPreset
    {
        public GraphicsPreset(string name, GraphicsQuality quality)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A graphics preset needs a name.", nameof(name));
            }

            Name = name;
            Quality = quality ?? throw new ArgumentNullException(nameof(quality));
        }

        public string Name { get; }

        public GraphicsQuality Quality { get; }
    }
}

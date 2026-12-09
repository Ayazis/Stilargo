using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>Graphics.json</c>'s <c>presets</c>: a name and its quality.</summary>
    [Serializable]
    public sealed class GraphicsPresetConfig
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string name = string.Empty;
        [SerializeField] private GraphicsQualityConfig quality = new GraphicsQualityConfig();

        public GraphicsPreset ToPreset()
        {
            return new GraphicsPreset(name, quality.ToQuality());
        }
    }
}

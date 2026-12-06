using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Graphics.json</c>; see <see cref="RenderScaleSettings"/>.</summary>
    [Serializable]
    public sealed class GraphicsConfig
    {
        public const string FileName = "Graphics.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float renderScalePercent = RenderScaleSettings.MaxPercent;

        public static RenderScaleSettings Load()
        {
            return ConfigFile.Read<GraphicsConfig>(FileName).ToSettings();
        }

        public RenderScaleSettings ToSettings()
        {
            try
            {
                return new RenderScaleSettings(renderScalePercent);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

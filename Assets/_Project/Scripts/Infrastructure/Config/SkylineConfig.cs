using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Skyline.json</c>; see <see cref="SkylineSettings"/>.</summary>
    [Serializable]
    public sealed class SkylineConfig
    {
        public const string FileName = "Skyline.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float gapMetres = SkylineSettings.DefaultGapMetres;
        [SerializeField] private float depthMetres = SkylineSettings.DefaultDepthMetres;
        [SerializeField] private float maxHeightMetres = SkylineSettings.DefaultMaxHeightMetres;
        [SerializeField] private int segments = SkylineSettings.DefaultSegments;

        public static SkylineSettings Load()
        {
            return ConfigFile.Read<SkylineConfig>(FileName).ToSettings();
        }

        public SkylineSettings ToSettings()
        {
            try
            {
                var settings = new SkylineSettings().WithShape(gapMetres, depthMetres, maxHeightMetres).WithSegments(segments);
                return isEnabled ? settings : settings.Disabled();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

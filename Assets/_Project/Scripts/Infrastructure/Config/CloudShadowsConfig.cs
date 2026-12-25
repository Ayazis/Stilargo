using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>CloudShadows.json</c>; see <see cref="CloudShadowSettings"/>.</summary>
    [Serializable]
    public sealed class CloudShadowsConfig
    {
        public const string FileName = "CloudShadows.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float darkestShare = CloudShadowSettings.DefaultDarkestShare;
        [SerializeField] private float sizeMetres = CloudShadowSettings.DefaultSizeMetres;
        [SerializeField] private float driftMetresPerSecond = CloudShadowSettings.DefaultDriftMetresPerSecond;

        public static CloudShadowSettings Load()
        {
            return ConfigFile.Read<CloudShadowsConfig>(FileName).ToSettings();
        }

        public CloudShadowSettings ToSettings()
        {
            try
            {
                return new CloudShadowSettings().Enabled(isEnabled).With(darkestShare, sizeMetres, driftMetresPerSecond);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

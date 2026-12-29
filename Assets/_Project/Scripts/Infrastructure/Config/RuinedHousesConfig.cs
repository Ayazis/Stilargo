using System;
using System.Linq;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>RuinedHouses.json</c>; see <see cref="RuinedHousesSettings"/>.</summary>
    [Serializable]
    public sealed class RuinedHousesConfig
    {
        public const string FileName = "RuinedHouses.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private GroundAreaEntry[] areas = Array.Empty<GroundAreaEntry>();

        public static RuinedHousesSettings Load()
        {
            return ConfigFile.Read<RuinedHousesConfig>(FileName).ToSettings();
        }

        public RuinedHousesSettings ToSettings()
        {
            try
            {
                return new RuinedHousesSettings(isEnabled, areas.Select(area => area.ToRect()));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

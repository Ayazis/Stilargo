using System;
using System.Linq;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>BuildingVariation.json</c>; see <see cref="BuildingVariationSettings"/>.</summary>
    [Serializable]
    public sealed class BuildingVariationConfig
    {
        public const string FileName = "BuildingVariation.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private TintSlotEntry[] slots = Array.Empty<TintSlotEntry>();

        public static BuildingVariationSettings Load()
        {
            return ConfigFile.Read<BuildingVariationConfig>(FileName).ToSettings();
        }

        public BuildingVariationSettings ToSettings()
        {
            try
            {
                return new BuildingVariationSettings(isEnabled, slots.Select(slot => slot.ToSlot()));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

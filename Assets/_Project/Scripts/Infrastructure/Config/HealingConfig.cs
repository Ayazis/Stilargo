using System;
using Stilargo.Core.Healing;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Healing.json</c>. Defaults match a new <see cref="HealingSettings"/>.</summary>
    [Serializable]
    public sealed class HealingConfig
    {
        public const string FileName = "Healing.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float houseHealFractionPerSecond = HealingSettings.DefaultHouseHealFractionPerSecond;

        public static HealingSettings Load()
        {
            return ConfigFile.Read<HealingConfig>(FileName).ToSettings();
        }

        public HealingSettings ToSettings()
        {
            try
            {
                return new HealingSettings().WithHouseHealing(houseHealFractionPerSecond);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

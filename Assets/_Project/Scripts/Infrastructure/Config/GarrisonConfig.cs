using System;
using Stilargo.Core.Garrison;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    [Serializable]
    public sealed class GarrisonConfig
    {
        public const string FileName = "Garrison.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float windowFireArcDegrees = GarrisonCombatSettings.DefaultWindowFireArcDegrees;
        [SerializeField] private float windowSwitchCooldownSeconds = GarrisonCombatSettings.DefaultWindowSwitchCooldownSeconds;

        public static GarrisonCombatSettings Load()
        {
            return ConfigFile.Read<GarrisonConfig>(FileName).ToSettings();
        }

        public GarrisonCombatSettings ToSettings()
        {
            try
            {
                return new GarrisonCombatSettings().WithWindows(windowFireArcDegrees, windowSwitchCooldownSeconds);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

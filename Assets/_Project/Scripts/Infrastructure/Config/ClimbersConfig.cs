using System;
using Stilargo.Core.City.Growth;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Climbers.json</c>; see <see cref="ClimberSettings"/>.</summary>
    [Serializable]
    public sealed class ClimbersConfig
    {
        public const string FileName = "Climbers.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float heavyHouseShare = ClimberSettings.DefaultHeavyShare;
        [SerializeField] private float lightHouseShare = ClimberSettings.DefaultLightShare;
        [SerializeField] private float heavyWallCover = ClimberSettings.DefaultHeavyCover;
        [SerializeField] private float lightWallCover = ClimberSettings.DefaultLightCover;
        [SerializeField] private float openingClearanceMetres = ClimberSettings.DefaultOpeningClearanceMetres;

        public static ClimberSettings Load()
        {
            return ConfigFile.Read<ClimbersConfig>(FileName).ToSettings();
        }

        public ClimberSettings ToSettings()
        {
            try
            {
                return new ClimberSettings().Enabled(isEnabled).OnHouses(heavyHouseShare, lightHouseShare).Covering(heavyWallCover, lightWallCover).KeepingClear(openingClearanceMetres);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

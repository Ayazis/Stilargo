using System;
using Stilargo.Core.City.Growth;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Meadow.json</c>; see <see cref="MeadowSettings"/>.</summary>
    [Serializable]
    public sealed class MeadowConfig
    {
        public const string FileName = "Meadow.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float tileSpacingMetres = MeadowSettings.DefaultTileSpacingMetres;
        [SerializeField] private float leastGrass = MeadowSettings.DefaultLeastGrass;
        [SerializeField] private float heightVariation = MeadowSettings.DefaultHeightVariation;
        [SerializeField] private float pathShare = MeadowSettings.DefaultPathShare;
        [SerializeField] private float pathSpacingMetres = MeadowSettings.DefaultPathSpacingMetres;
        [SerializeField] private float weedyShare = MeadowSettings.DefaultMixedShare;
        [SerializeField] private float propClearanceMetres = MeadowSettings.DefaultPropClearanceMetres;

        public static MeadowSettings Load()
        {
            return ConfigFile.Read<MeadowConfig>(FileName).ToSettings();
        }

        public MeadowSettings ToSettings()
        {
            try
            {
                return new MeadowSettings().Enabled(isEnabled).Growing(tileSpacingMetres, leastGrass, heightVariation).WithPaths(pathShare, pathSpacingMetres).Mixed(weedyShare, propClearanceMetres);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

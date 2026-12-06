using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>BuildingWear.json</c>; see <see cref="BuildingWearSettings"/>.</summary>
    [Serializable]
    public sealed class BuildingWearConfig
    {
        public const string FileName = "BuildingWear.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private int maxRoofMossPatches = BuildingWearSettings.DefaultMaxRoofMossPatches;
        [SerializeField] private float minRoofMossMetres = BuildingWearSettings.DefaultMinRoofMossMetres;
        [SerializeField] private float maxRoofMossMetres = BuildingWearSettings.DefaultMaxRoofMossMetres;

        public static BuildingWearSettings Load()
        {
            return ConfigFile.Read<BuildingWearConfig>(FileName).ToSettings();
        }

        public BuildingWearSettings ToSettings()
        {
            try
            {
                var settings = new BuildingWearSettings()
                    .WithRoofMoss(maxRoofMossPatches, minRoofMossMetres, maxRoofMossMetres);
                return isEnabled ? settings : settings.Disabled();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

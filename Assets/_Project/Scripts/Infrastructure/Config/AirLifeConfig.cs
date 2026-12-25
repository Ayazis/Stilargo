using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>AirLife.json</c>; see <see cref="AirLifeSettings"/>.</summary>
    [Serializable]
    public sealed class AirLifeConfig
    {
        public const string FileName = "AirLife.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float leavesPerSecond = AirLifeSettings.DefaultLeavesPerSecond;
        [SerializeField] private float leafAreaMetres = AirLifeSettings.DefaultLeafAreaMetres;
        [SerializeField] private int mothsPerLamp = AirLifeSettings.DefaultMothsPerLamp;
        [SerializeField] private int birds = AirLifeSettings.DefaultBirds;
        [SerializeField] private float birdHeightMetres = AirLifeSettings.DefaultBirdHeightMetres;
        [SerializeField] private float birdCircleMetres = AirLifeSettings.DefaultBirdCircleMetres;

        public static AirLifeSettings Load()
        {
            return ConfigFile.Read<AirLifeConfig>(FileName).ToSettings();
        }

        public AirLifeSettings ToSettings()
        {
            try
            {
                return new AirLifeSettings().Enabled(isEnabled).WithLeaves(leavesPerSecond, leafAreaMetres).WithMoths(mothsPerLamp).WithBirds(birds, birdHeightMetres, birdCircleMetres);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

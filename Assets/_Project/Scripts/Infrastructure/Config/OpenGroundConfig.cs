using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>OpenGround.json</c>; see <see cref="OpenGroundSettings"/>.</summary>
    [Serializable]
    public sealed class OpenGroundConfig
    {
        public const string FileName = "OpenGround.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string[] gardenProps = Array.Empty<string>();
        [SerializeField] private string[] yardProps = Array.Empty<string>();
        [SerializeField] private string[] meadowProps = Array.Empty<string>();
        [SerializeField] private string[] plazaProps = Array.Empty<string>();
        [SerializeField] private bool areFieldsFarmed;
        [SerializeField] private bool areMarketStallsUp;
        [SerializeField] private bool areCafeTerracesOpen;

        public static OpenGroundSettings Load()
        {
            return ConfigFile.Read<OpenGroundConfig>(FileName).ToSettings();
        }

        public OpenGroundSettings ToSettings()
        {
            try
            {
                return new OpenGroundSettings()
                    .WithPlotProps(gardenProps, yardProps, meadowProps)
                    .WithPlazaProps(plazaProps)
                    .WithDailyLife(areFieldsFarmed, areMarketStallsUp, areCafeTerracesOpen);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

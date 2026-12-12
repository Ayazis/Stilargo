using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Ivy.json</c>; see <see cref="IvySettings"/>.</summary>
    [Serializable]
    public sealed class IvyConfig
    {
        public const string FileName = "Ivy.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isShown = true;
        [SerializeField] private int variantsInUse = IvySettings.DefaultVariantsInUse;
        [SerializeField] private bool leavesCastShadows = true;

        public static IvySettings Load()
        {
            return ConfigFile.Read<IvyConfig>(FileName).ToSettings();
        }

        public IvySettings ToSettings()
        {
            try
            {
                return new IvySettings(isShown, variantsInUse, leavesCastShadows);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

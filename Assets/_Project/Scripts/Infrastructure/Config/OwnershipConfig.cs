using System;
using Stilargo.Core.Intel;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Ownership.json</c>. Defaults match a new <see cref="IntelSettings"/>.</summary>
    [Serializable]
    public sealed class OwnershipConfig
    {
        public const string FileName = "Ownership.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float closeLookMetres = IntelSettings.DefaultCloseLookMetres;
        [SerializeField] private int scoutReconLevel = IntelSettings.DefaultScoutReconLevel;
        [SerializeField] private float lastKnownMarkerSeconds = IntelSettings.DefaultLastKnownMarkerSeconds;

        public static IntelSettings Load()
        {
            return ConfigFile.Read<OwnershipConfig>(FileName).ToSettings();
        }

        public IntelSettings ToSettings()
        {
            try
            {
                return new IntelSettings()
                    .WithCloseLook(closeLookMetres)
                    .WithScoutReconLevel(scoutReconLevel)
                    .WithLastKnownMarkerSeconds(lastKnownMarkerSeconds);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

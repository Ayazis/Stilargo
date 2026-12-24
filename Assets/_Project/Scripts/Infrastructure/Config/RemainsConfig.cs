using System;
using System.Linq;
using Stilargo.Core.City.Remains;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Remains.json</c>; see <see cref="RemainsSettings"/>.</summary>
    [Serializable]
    public sealed class RemainsConfig
    {
        public const string FileName = "Remains.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float clearanceMetres = RemainsSettings.DefaultClearanceMetres;
        [SerializeField] private RemainsGroupEntry[] groups = Array.Empty<RemainsGroupEntry>();

        public static RemainsSettings Load()
        {
            return ConfigFile.Read<RemainsConfig>(FileName).ToSettings();
        }

        public RemainsSettings ToSettings()
        {
            try
            {
                RemainsSettings settings = new RemainsSettings()
                    .WithClearance(clearanceMetres)
                    .WithGroups(groups.Select(group => group.ToGroup()));
                return isEnabled ? settings : settings.Disabled();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

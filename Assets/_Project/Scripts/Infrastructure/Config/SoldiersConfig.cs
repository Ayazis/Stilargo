using System;
using System.Linq;
using Stilargo.Core.Soldiers;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Soldiers.json</c>. Defaults match a new <see cref="SoldierSettings"/>.</summary>
    [Serializable]
    public sealed class SoldiersConfig
    {
        public const string FileName = "Soldiers.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int maxSkillLevel = SoldierSettings.DefaultMaxLevel;
        [SerializeField] private float hitChancePerMarksmanshipLevel = SoldierSettings.DefaultHitChancePerMarksmanshipLevel;
        [SerializeField] private float maxHitChance = SoldierSettings.DefaultMaxHitChance;
        [SerializeField] private float sightMetresPerReconLevel = SoldierSettings.DefaultSightMetresPerReconLevel;
        [SerializeField] private int startingSkillLevelMin = SoldierSettings.DefaultStartingLevelMin;
        [SerializeField] private int startingSkillLevelMax = SoldierSettings.DefaultStartingLevelMax;
        [SerializeField] private string[] names = SoldierSettings.DefaultNamePool.ToArray();

        public static SoldierSettings Load()
        {
            return ConfigFile.Read<SoldiersConfig>(FileName).ToSettings();
        }

        public SoldierSettings ToSettings()
        {
            try
            {
                // Starting levels are reset to the lowest first, so the max level and the range can be set in either order.
                return new SoldierSettings()
                    .WithStartingLevels(0, 0)
                    .WithMaxLevel(maxSkillLevel)
                    .WithStartingLevels(startingSkillLevelMin, startingSkillLevelMax)
                    .WithMarksmanship(hitChancePerMarksmanshipLevel, maxHitChance)
                    .WithSightPerReconLevel(sightMetresPerReconLevel)
                    .WithNamePool(names ?? Array.Empty<string>());
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

using System;
using System.Linq;
using Stilargo.Core.Soldiers;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Experience.json</c>. Defaults match a new <see cref="ExperienceSettings"/>.</summary>
    [Serializable]
    public sealed class ExperienceConfig
    {
        public const string FileName = "Experience.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int experiencePerHit = ExperienceSettings.DefaultExperiencePerHit;
        [SerializeField] private int experiencePerKill = ExperienceSettings.DefaultExperiencePerKill;
        [SerializeField] private int experiencePerSighting = ExperienceSettings.DefaultExperiencePerSighting;
        [SerializeField] private int experiencePerRepair = ExperienceSettings.DefaultExperiencePerRepair;
        [SerializeField] private int experiencePerFortification = ExperienceSettings.DefaultExperiencePerFortification;
        [SerializeField] private int experiencePerHeal = ExperienceSettings.DefaultExperiencePerHeal;
        [SerializeField] private int[] totalExperiencePerLevel = ExperienceSettings.DefaultTotalExperiencePerLevel.ToArray();
        [SerializeField] private float levelUpNoticeSeconds = ExperienceSettings.DefaultLevelUpNoticeSeconds;
        [SerializeField] private int maxLevelUpNotices = ExperienceSettings.DefaultMaxLevelUpNotices;

        public static ExperienceSettings Load()
        {
            return ConfigFile.Read<ExperienceConfig>(FileName).ToSettings();
        }

        public ExperienceSettings ToSettings()
        {
            try
            {
                return new ExperienceSettings()
                    .WithCombatAwards(experiencePerHit, experiencePerKill, experiencePerSighting)
                    .WithSupportAwards(experiencePerRepair, experiencePerFortification, experiencePerHeal)
                    .WithTotalExperiencePerLevel(totalExperiencePerLevel ?? Array.Empty<int>())
                    .WithLevelUpNotices(levelUpNoticeSeconds, maxLevelUpNotices);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

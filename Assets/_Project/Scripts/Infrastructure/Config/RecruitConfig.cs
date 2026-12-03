using System;
using Stilargo.Core.Recruitment;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Recruit.json</c>. Defaults match a new <see cref="RecruitSettings"/>.</summary>
    [Serializable]
    public sealed class RecruitConfig
    {
        public const string FileName = "Recruit.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float cooldownSeconds = RecruitSettings.DefaultCooldownSeconds;
        [SerializeField] private int maxLivingUnits = RecruitSettings.DefaultMaxLivingUnits;
        [SerializeField] private RecruitTierEntry raw = new RecruitTierEntry(RecruitSettings.DefaultRaw);
        [SerializeField] private RecruitTierEntry trained = new RecruitTierEntry(RecruitSettings.DefaultTrained);
        [SerializeField] private RecruitTierEntry specialist = new RecruitTierEntry(RecruitSettings.DefaultSpecialist);

        public static RecruitSettings Load()
        {
            return ConfigFile.Read<RecruitConfig>(FileName).ToSettings();
        }

        public RecruitSettings ToSettings()
        {
            try
            {
                return new RecruitSettings()
                    .WithCooldown(cooldownSeconds)
                    .WithMaxLivingUnits(maxLivingUnits)
                    .WithTier(RecruitTier.Raw, raw.ToSettings(nameof(raw)))
                    .WithTier(RecruitTier.Trained, trained.ToSettings(nameof(trained)))
                    .WithTier(RecruitTier.Specialist, specialist.ToSettings(nameof(specialist)));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

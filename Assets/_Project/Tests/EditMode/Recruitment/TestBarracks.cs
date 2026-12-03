using Stilargo.Core.Economy;
using Stilargo.Core.Recruitment;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Recruitment
{
    /// <summary>Builds barracks for tests: every tier can share one price, and skill rolls always land on the range's low end.</summary>
    public static class TestBarracks
    {
        public static RecruitSettings SettingsWithCost(int costMoney)
        {
            return new RecruitSettings()
                .WithTier(RecruitTier.Raw, RecruitTierSettings.Uniform(costMoney, RecruitSettings.DefaultRaw.SkillLevels))
                .WithTier(RecruitTier.Trained, RecruitTierSettings.Uniform(costMoney, RecruitSettings.DefaultTrained.SkillLevels))
                .WithTier(RecruitTier.Specialist, new RecruitTierSettings(
                    costMoney, RecruitSettings.DefaultSpecialist.SkillLevels, RecruitSettings.DefaultSpecialist.SpecialtyLevels));
        }

        public static Barracks Create(Wallet wallet, RecruitSettings settings, IRecruitSpawner spawner)
        {
            return new Barracks(wallet, spawner, new RecruitOutfitter(settings, new FakeRandomSource(0f)), settings);
        }
    }
}

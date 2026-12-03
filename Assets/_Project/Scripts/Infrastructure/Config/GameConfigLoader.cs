using Stilargo.Gameplay.Composition;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>Loads every feature's config file into one <see cref="GameConfig"/>; add new files here.</summary>
    public static class GameConfigLoader
    {
        public static GameConfig Load()
        {
            return new GameConfig(FortificationConfig.Load(), HillConfig.Load(), EconomyConfig.Load(), IncomeConfig.Load())
                .WithCombat(CombatConfig.Load())
                .WithVision(VisionConfig.Load())
                .WithDistrict(BuildingsConfig.Load())
                .WithTown(TownConfig.Load())
                .WithAudio(AudioConfig.Load())
                .WithRecruit(RecruitConfig.Load())
                .WithSoldiers(SoldiersConfig.Load())
                .WithExperience(ExperienceConfig.Load())
                .WithInjuries(InjuriesConfig.Load())
                .WithSuppression(SuppressionConfig.Load())
                .WithAiVsAi(AiVsAiConfig.Load())
                .WithAiProfiles(AiProfilesConfig.Load())
                .WithHealing(HealingConfig.Load())
                .WithSound(SoundConfig.Load())
                .WithMutants(MutantsConfig.Load())
                .WithTerritory(TerritoryConfig.Load())
                .WithMatch(MatchConfig.Load())
                .WithCapture(CaptureConfig.Load());
        }
    }
}

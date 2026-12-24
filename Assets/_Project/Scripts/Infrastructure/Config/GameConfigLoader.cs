using System;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Composition;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>Loads every feature's config file into one <see cref="GameConfig"/>; add new files here.</summary>
    public static class GameConfigLoader
    {
        public static GameConfig Load()
        {
            InteriorsConfig interiors = InteriorsConfig.Load();
            StartHouseConfig startHouse = StartHouseConfig.Load();
            StartHouseSettings startHouseLayout = startHouse.ToSettings();
            GameConfig config = new GameConfig(FortificationConfig.Load(), HillConfig.Load(), EconomyConfig.Load(), IncomeConfig.Load())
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
                .WithHud(HudConfig.Load())
                .WithSound(SoundConfig.Load())
                .WithSoundTravel(SoundWavesConfig.Load())
                .WithMutants(MutantsConfig.Load())
                .WithDoors(DoorsConfig.Load())
                .WithHighlight(HighlightConfig.Load())
                .WithGarrison(GarrisonConfig.Load())
                .WithTerritory(TerritoryConfig.Load())
                .WithMatch(MatchConfig.Load())
                .WithTraining(TrainingConfig.Load())
                .WithCapture(CaptureConfig.Load())
                .WithInteriors(interiors.ToSettings(), interiors.ToRoomSearchText())
                .WithStartHouse(startHouseLayout, startHouse.ToLook(startHouseLayout))
                .WithRoomDressing(RoomDressingConfig.Load())
                .WithStartHouseWear(StartHouseWearConfig.Load())
                .WithCameraLimits(CameraConfig.Load())
                .WithIntel(OwnershipConfig.Load())
                .WithPerformance(PerformanceConfig.Load())
                .WithShadows(ShadowsConfig.Load())
                .WithWater(WaterConfig.Load())
                .WithSurfaceWear(SurfaceWearConfig.Load())
                .WithLighting(LightingConfig.Load())
                .WithBuildingVariation(BuildingVariationConfig.Load())
                .WithWind(WindConfig.Load())
                .WithIvy(IvyConfig.Load())
                .WithStreetDetail(StreetDetailConfig.Load())
                .WithBuildingWear(BuildingWearConfig.Load())
                .WithVegetation(VegetationConfig.Load())
                .WithOpenGround(OpenGroundConfig.Load())
                .WithGroundWear(GroundWearConfig.Load())
                .WithSkyline(SkylineConfig.Load())
                .WithGraphicsPresets(GraphicsConfig.Load())
                .WithPhotoTour(PhotoTourConfig.Load());
            RequireLevelsWithinSkillCap(config);
            PinTourLighting(config);
            return config;
        }

        // A look review compares builds shot by shot, so it must not draw a random lighting preset.
        private static void PinTourLighting(GameConfig config)
        {
            string presetName = config.PhotoTour.LightingPresetName;
            if (presetName == null)
            {
                return;
            }

            try
            {
                config.WithLighting(config.Lighting.Pinned(presetName));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{PhotoTourConfig.FileName} is invalid: lightingPresetName '{presetName}' is not a preset in {LightingConfig.FileName}.", exception);
            }
        }

        // Recruit tiers and training are set in their own files but must stay below the max level from Soldiers.json.
        private static void RequireLevelsWithinSkillCap(GameConfig config)
        {
            int maxLevel = config.Soldiers.MaxLevel;
            if (config.Recruit.HighestStartingLevel > maxLevel)
            {
                throw new InvalidOperationException(
                    $"{RecruitConfig.FileName} is invalid: a tier starts at level {config.Recruit.HighestStartingLevel}, above maxSkillLevel {maxLevel} in {SoldiersConfig.FileName}.");
            }

            if (config.Training.MaxTrainingLevel > maxLevel)
            {
                throw new InvalidOperationException(
                    $"{TrainingConfig.FileName} is invalid: maxTrainingLevel {config.Training.MaxTrainingLevel} is above maxSkillLevel {maxLevel} in {SoldiersConfig.FileName}.");
            }
        }
    }
}

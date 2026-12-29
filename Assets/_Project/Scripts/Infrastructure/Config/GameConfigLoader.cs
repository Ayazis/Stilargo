using System;
using Stilargo.Core.Difficulties;
using Stilargo.Core.Mutants;
using Stilargo.Core.Scenarios;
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
                .WithSightCones(SightConesConfig.Load())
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
                .WithWaterWaves(WaterWavesConfig.Load())
                .WithSurfaceWear(SurfaceWearConfig.Load())
                .WithLighting(LightingConfig.Load())
                .WithBuildingVariation(BuildingVariationConfig.Load())
                .WithRuinedHouses(RuinedHousesConfig.Load())
                .WithWind(WindConfig.Load())
                .WithIvy(IvyConfig.Load())
                .WithStreetDetail(StreetDetailConfig.Load())
                .WithBuildingWear(BuildingWearConfig.Load())
                .WithVegetation(VegetationConfig.Load())
                .WithWoodland(WoodlandConfig.Load())
                .WithOvergrowth(ClimbersConfig.Load(), MeadowConfig.Load())
                .WithMist(MistConfig.Load())
                .WithCloudShadows(CloudShadowsConfig.Load())
                .WithAirLife(AirLifeConfig.Load())
                .WithOpenGround(OpenGroundConfig.Load())
                .WithGroundWear(GroundWearConfig.Load())
                .WithRemains(RemainsConfig.Load())
                .WithSkyline(SkylineConfig.Load())
                .WithGraphicsPresets(GraphicsConfig.Load())
                .WithPhotoTour(PhotoTourConfig.Load())
                .WithPharmacy(PharmacyConfig.Load())
                .WithPlaytest(PlaytestArguments.Parse(Environment.GetCommandLineArgs()));
            RequireLevelsWithinSkillCap(config);
            PinTourLighting(config);
            LeaveOutPharmacyWhereItDoesNotFit(config);
            ChooseStart(config);
            SetDifficulty(config);
            AdaptToPharmacy(config);
            SoftenPlaytest(config.Mutants, config.Playtest);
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

        // Two AIs can't play the scenario, and photo tours compare builds in the normal match unless they ask for it.
        private static void LeaveOutPharmacyWhereItDoesNotFit(GameConfig config)
        {
            bool isUnwantedOnTour = config.PhotoTour.IsRequested && !config.PhotoTour.IsPharmacyScenario;
            if (config.AiVsAi.IsEnabled || isUnwantedOnTour)
            {
                config.WithPharmacy(config.Pharmacy.SwitchedTo(false));
            }
        }

        // Photo tours and self-played runs know their own way from the normal start, whatever the player is trying out.
        private static void ChooseStart(GameConfig config)
        {
            bool isUnattended = config.PhotoTour.IsRequested || config.Playtest.IsRequested;
            ScenarioStart configured = isUnattended ? ScenarioStart.Normal : config.Pharmacy.Start;
            config.Pharmacy.WithStart(StartArguments.Parse(Environment.GetCommandLineArgs()) ?? configured);
        }

        // Before the scenario hands its numbers to the mutants. Photo tours and self-played runs compare builds, so they ignore
        // what the player picked.
        private static void SetDifficulty(GameConfig config)
        {
            bool isComparison = config.PhotoTour.IsRequested || config.Playtest.IsRequested;
            IDifficultyStore store = isComparison ? new NoSavedDifficulty() : (IDifficultyStore)new DifficultyFile();
            var difficulty = new DifficultyChoice(DifficultyConfig.Load(), store);
            DifficultyAdjustment.Apply(difficulty.Current, config.Combat);
            DifficultyAdjustment.Apply(difficulty.Current, config.Mutants);
            DifficultyAdjustment.Apply(difficulty.Current, config.Pharmacy);
            difficulty.PickChanged += () => DifficultyAdjustment.ApplyProtection(difficulty, config.Combat, config.Pharmacy);
            config.WithDifficulty(difficulty);
        }

        // So one unlucky hit doesn't end a run that is meant to try every step.
        private static void SoftenPlaytest(MutantSettings mutants, PlaytestSettings playtest)
        {
            if (playtest.IsRequested)
            {
                mutants.WithBody(mutants.MaxHealth, mutants.MoveSpeedMetresPerSecond, Math.Max(mutants.AttackRangeMetres, mutants.SightRangeMetres * playtest.SightShare));
                mutants.WithAttack(mutants.AttackRangeMetres, mutants.DamagePerHit * playtest.DamageShare, mutants.SecondsBetweenAttacks);
            }
        }

        // In a match barricades hold for good; the scenario's siege needs them to give. Its mutants can also be lured for
        // longer, since one hit ends the run early on.
        private static void AdaptToPharmacy(GameConfig config)
        {
            if (config.Pharmacy.IsEnabled)
            {
                config.Doors
                    .WithStrength(config.Doors.DoorHitPoints, config.Pharmacy.Siege.BarricadeHitPoints)
                    .WithBarricadesBreaking(true);
                config.Mutants.WithInspecting(config.Pharmacy.MutantInspectSeconds);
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

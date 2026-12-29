using System;
using Stilargo.Core.Difficulties;
using Stilargo.Core.Camera;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.City.Remains;
using Stilargo.Core.City.Ground;
using Stilargo.Core.City.Growth;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Fog;
using AudioSettings = Stilargo.Core.Audio.AudioSettings;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hill;
using Stilargo.Core.Healing;
using Stilargo.Core.Hud;
using Stilargo.Core.Income;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Match;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Rival;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Selection;
using Stilargo.Core.Intel;
using Stilargo.Core.Injuries;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Sound;
using Stilargo.Core.Mutants;
using Stilargo.Core.Performance;
using Stilargo.Core.Rendering;
using Stilargo.Core.Territory;
using Stilargo.Core.Training;
using Stilargo.Core.Water;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Settings loaded from the JSON files in <c>StreamingAssets/Config</c>, one property per feature file section.
    /// The bootstrapper loads them; installers read what they need from <see cref="GameContext.Config"/>.
    /// </summary>
    public sealed class GameConfig
    {
        private const string DefaultProfileName = "Standard";

        public GameConfig(
            FortificationSettings fortifications,
            HillRivalSettings hillRival,
            EconomySettings economy,
            HouseIncomeSettings houseIncome)
        {
            Fortifications = fortifications ?? throw new ArgumentNullException(nameof(fortifications));
            HouseIncome = houseIncome ?? throw new ArgumentNullException(nameof(houseIncome));
            if (hillRival == null)
            {
                throw new ArgumentNullException(nameof(hillRival));
            }

            Economy = economy ?? throw new ArgumentNullException(nameof(economy));
            Hill = hillRival.Hill;
            Rival = hillRival.Rival;
        }

        /// <summary>From <c>Fortification.json</c>.</summary>
        public FortificationSettings Fortifications { get; }

        /// <summary>From the <c>hill</c> section of <c>Hill.json</c>.</summary>
        public HillSettings Hill { get; }

        /// <summary>From <c>Economy.json</c>.</summary>
        public EconomySettings Economy { get; }

        /// <summary>From the <c>rival</c> section of <c>Hill.json</c>.</summary>
        public RivalSettings Rival { get; }

        /// <summary>From <c>Income.json</c>.</summary>
        public HouseIncomeSettings HouseIncome { get; }

        /// <summary>From <c>Combat.json</c>; defaults until <see cref="WithCombat"/> is called.</summary>
        public CombatSettings Combat { get; private set; } = new CombatSettings();

        /// <summary>From <c>Vision.json</c>; defaults until <see cref="WithVision"/> is called.</summary>
        public VisionSettings Vision { get; private set; } = new VisionSettings();

        /// <summary>From <c>Buildings.json</c>; defaults until <see cref="WithDistrict"/> is called.</summary>
        public DistrictSettings District { get; private set; } = new DistrictSettings();

        /// <summary>From <c>Town.json</c>; defaults until <see cref="WithTown"/> is called.</summary>
        public TownSettings Town { get; private set; } = new TownSettings();

        /// <summary>From <c>Audio.json</c>; defaults until <see cref="WithAudio"/> is called.</summary>
        public AudioSettings Audio { get; private set; } = new AudioSettings();

        /// <summary>From <c>Recruit.json</c>; defaults until <see cref="WithRecruit"/> is called. Both sides use it.</summary>
        public RecruitSettings Recruit { get; private set; } = new RecruitSettings();

        /// <summary>From <c>AiVsAi.json</c>; off until <see cref="WithAiVsAi"/> is called.</summary>
        public AiVsAiSettings AiVsAi { get; private set; } = new AiVsAiSettings();

        /// <summary>
        /// From <c>AiProfiles.json</c>; until <see cref="WithAiProfiles"/> is called, one balanced, medium profile
        /// that keeps the values of <c>RivalAi.json</c>.
        /// </summary>
        public AiProfiles AiProfiles { get; private set; } =
            new AiProfiles(new[] { new AiStyle(DefaultProfileName) }, new[] { new AiDifficulty(DefaultProfileName) });

        public GameConfig WithAiProfiles(AiProfiles aiProfiles)
        {
            AiProfiles = aiProfiles ?? throw new ArgumentNullException(nameof(aiProfiles));
            return this;
        }

        /// <summary>From <c>Healing.json</c>; defaults until <see cref="WithHealing"/> is called. Both sides use it.</summary>
        public HealingSettings Healing { get; private set; } = new HealingSettings();

        /// <summary>From <c>SoundWaves.json</c>; defaults until <see cref="WithSoundTravel"/> is called.</summary>
        public SoundTravelSettings SoundTravel { get; private set; } = new SoundTravelSettings();

        /// <summary>From <c>Sound.json</c>; defaults until <see cref="WithSound"/> is called.</summary>
        public NoiseSettings Sound { get; private set; } = new NoiseSettings();

        /// <summary>From <c>Mutants.json</c>; defaults until <see cref="WithMutants"/> is called.</summary>
        public MutantSettings Mutants { get; private set; } = new MutantSettings();

        public GameConfig WithMutants(MutantSettings mutants)
        {
            Mutants = mutants ?? throw new ArgumentNullException(nameof(mutants));
            return this;
        }

        /// <summary>From <c>Doors.json</c>; defaults until <see cref="WithDoors"/> is called.</summary>
        public DoorSettings Doors { get; private set; } = new DoorSettings();

        public GameConfig WithDoors(DoorSettings doors)
        {
            Doors = doors ?? throw new ArgumentNullException(nameof(doors));
            return this;
        }

        /// <summary>From <c>Highlight.json</c>; defaults until <see cref="WithHighlight"/> is called.</summary>
        public HighlightSettings Highlight { get; private set; } = new HighlightSettings();

        public GameConfig WithHighlight(HighlightSettings highlight)
        {
            Highlight = highlight ?? throw new ArgumentNullException(nameof(highlight));
            return this;
        }

        /// <summary>From <c>Garrison.json</c>; defaults until <see cref="WithGarrison"/> is called.</summary>
        public GarrisonCombatSettings Garrison { get; private set; } = new GarrisonCombatSettings();

        public GameConfig WithGarrison(GarrisonCombatSettings garrison)
        {
            Garrison = garrison ?? throw new ArgumentNullException(nameof(garrison));
            return this;
        }

        public GameConfig WithSoundTravel(SoundTravelSettings soundTravel)
        {
            SoundTravel = soundTravel ?? throw new ArgumentNullException(nameof(soundTravel));
            return this;
        }

        public GameConfig WithSound(NoiseSettings sound)
        {
            Sound = sound ?? throw new ArgumentNullException(nameof(sound));
            return this;
        }

        public GameConfig WithHealing(HealingSettings healing)
        {
            Healing = healing ?? throw new ArgumentNullException(nameof(healing));
            return this;
        }

        /// <summary>From <c>Hud.json</c>; defaults until <see cref="WithHud"/> is called.</summary>
        public HudSettings Hud { get; private set; } = new HudSettings();

        public GameConfig WithHud(HudSettings hud)
        {
            Hud = hud ?? throw new ArgumentNullException(nameof(hud));
            return this;
        }

        /// <summary>From <c>Territory.json</c>; defaults until <see cref="WithTerritory"/> is called. Both sides use it.</summary>
        public TerritorySettings Territory { get; private set; } = new TerritorySettings();

        /// <summary>From <c>Match.json</c>; defaults until <see cref="WithMatch"/> is called.</summary>
        public MatchSettings Match { get; private set; } = new MatchSettings();

        public GameConfig WithMatch(MatchSettings match)
        {
            Match = match ?? throw new ArgumentNullException(nameof(match));
            return this;
        }

        public GameConfig WithTerritory(TerritorySettings territory)
        {
            Territory = territory ?? throw new ArgumentNullException(nameof(territory));
            return this;
        }

        public GameConfig WithAiVsAi(AiVsAiSettings aiVsAi)
        {
            AiVsAi = aiVsAi ?? throw new ArgumentNullException(nameof(aiVsAi));
            return this;
        }

        /// <summary>From <c>Soldiers.json</c>; defaults until <see cref="WithSoldiers"/> is called. Both sides use it.</summary>
        public SoldierSettings Soldiers { get; private set; } = new SoldierSettings();

        public GameConfig WithSoldiers(SoldierSettings soldiers)
        {
            Soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
            return this;
        }

        /// <summary>From <c>Suppression.json</c>; defaults until <see cref="WithSuppression"/> is called. Both sides use it.</summary>
        public SuppressionSettings Suppression { get; private set; } = new SuppressionSettings();

        public GameConfig WithSuppression(SuppressionSettings suppression)
        {
            Suppression = suppression ?? throw new ArgumentNullException(nameof(suppression));
            return this;
        }

        /// <summary>From <c>Injuries.json</c>; defaults until <see cref="WithInjuries"/> is called. Both sides use it.</summary>
        public InjurySettings Injuries { get; private set; } = new InjurySettings();

        public GameConfig WithInjuries(InjurySettings injuries)
        {
            Injuries = injuries ?? throw new ArgumentNullException(nameof(injuries));
            return this;
        }

        /// <summary>From <c>Experience.json</c>; defaults until <see cref="WithExperience"/> is called. Both sides use it.</summary>
        public ExperienceSettings Experience { get; private set; } = new ExperienceSettings();

        public GameConfig WithExperience(ExperienceSettings experience)
        {
            Experience = experience ?? throw new ArgumentNullException(nameof(experience));
            return this;
        }

        /// <summary>From <c>Ownership.json</c>; defaults until <see cref="WithIntel"/> is called. Both sides use it.</summary>
        public IntelSettings Intel { get; private set; } = new IntelSettings();

        public GameConfig WithIntel(IntelSettings intel)
        {
            Intel = intel ?? throw new ArgumentNullException(nameof(intel));
            return this;
        }

        /// <summary>From <c>Capture.json</c>; defaults until <see cref="WithCapture"/> is called. Both sides use it.</summary>
        public CaptureSettings Capture { get; private set; } = new CaptureSettings();

        public GameConfig WithCapture(CaptureSettings capture)
        {
            Capture = capture ?? throw new ArgumentNullException(nameof(capture));
            return this;
        }

        /// <summary>From <c>Interiors.json</c>; defaults until <see cref="WithInteriors"/> is called. Both sides use it.</summary>
        public InteriorSettings Interiors { get; private set; } = new InteriorSettings();

        /// <summary>The building panel's room line wording, from <c>Interiors.json</c>.</summary>
        public RoomSearchText RoomSearchText { get; private set; } = new RoomSearchText();

        public GameConfig WithInteriors(InteriorSettings interiors, RoomSearchText roomSearchText)
        {
            Interiors = interiors ?? throw new ArgumentNullException(nameof(interiors));
            RoomSearchText = roomSearchText ?? throw new ArgumentNullException(nameof(roomSearchText));
            return this;
        }

        /// <summary>The camera's height and tilt range, from <c>Camera.json</c>; defaults until <see cref="WithCameraLimits"/>.</summary>
        public CameraLimits CameraLimits { get; private set; } = new CameraLimits();

        public GameConfig WithCameraLimits(CameraLimits cameraLimits)
        {
            CameraLimits = cameraLimits ?? throw new ArgumentNullException(nameof(cameraLimits));
            return this;
        }

        /// <summary>The start house's interior layout, from <c>StartHouse.json</c>; defaults until <see cref="WithStartHouse"/>.</summary>
        public StartHouseSettings StartHouse { get; private set; } = new StartHouseSettings();

        /// <summary>How the grey-box start house is built, from <c>StartHouse.json</c>.</summary>
        public StartHouseLook StartHouseLook { get; private set; } = new StartHouseLook();

        public GameConfig WithStartHouse(StartHouseSettings startHouse, StartHouseLook look)
        {
            StartHouse = startHouse ?? throw new ArgumentNullException(nameof(startHouse));
            StartHouseLook = look ?? throw new ArgumentNullException(nameof(look));
            return this;
        }

        /// <summary>The start house's wall paint, props and window light, from <c>RoomDressing.json</c>.</summary>
        public RoomDressingSettings RoomDressing { get; private set; } = RoomDressingSettings.Bare;

        public GameConfig WithRoomDressing(RoomDressingSettings roomDressing)
        {
            RoomDressing = roomDressing ?? throw new ArgumentNullException(nameof(roomDressing));
            return this;
        }

        /// <summary>What the years did to the start house's walls, from <c>StartHouseWear.json</c>.</summary>
        public WallWearSettings StartHouseWear { get; private set; } = new WallWearSettings();

        public GameConfig WithStartHouseWear(WallWearSettings startHouseWear)
        {
            StartHouseWear = startHouseWear ?? throw new ArgumentNullException(nameof(startHouseWear));
            return this;
        }

        /// <summary>From <c>Training.json</c>; defaults until <see cref="WithTraining"/> is called. Both sides use it.</summary>
        public TrainingSettings Training { get; private set; } = new TrainingSettings();

        public GameConfig WithTraining(TrainingSettings training)
        {
            Training = training ?? throw new ArgumentNullException(nameof(training));
            return this;
        }

        public GameConfig WithRecruit(RecruitSettings recruit)
        {
            Recruit = recruit ?? throw new ArgumentNullException(nameof(recruit));
            return this;
        }

        public GameConfig WithCombat(CombatSettings combat)
        {
            Combat = combat ?? throw new ArgumentNullException(nameof(combat));
            return this;
        }

        public GameConfig WithVision(VisionSettings vision)
        {
            Vision = vision ?? throw new ArgumentNullException(nameof(vision));
            return this;
        }

        public GameConfig WithDistrict(DistrictSettings district)
        {
            District = district ?? throw new ArgumentNullException(nameof(district));
            return this;
        }

        public GameConfig WithTown(TownSettings town)
        {
            Town = town ?? throw new ArgumentNullException(nameof(town));
            return this;
        }

        /// <summary>From <c>Performance.json</c>; defaults until <see cref="WithPerformance"/> is called.</summary>
        public PerformanceSettings Performance { get; private set; } = new PerformanceSettings();

        public GameConfig WithPerformance(PerformanceSettings performance)
        {
            Performance = performance ?? throw new ArgumentNullException(nameof(performance));
            return this;
        }

        /// <summary>From <c>Shadows.json</c>; defaults until <see cref="WithShadows"/> is called.</summary>
        public ShadowFitSettings Shadows { get; private set; } = new ShadowFitSettings();

        public GameConfig WithShadows(ShadowFitSettings shadows)
        {
            Shadows = shadows ?? throw new ArgumentNullException(nameof(shadows));
            return this;
        }

        /// <summary>From <c>SurfaceWear.json</c>; defaults until <see cref="WithSurfaceWear"/> is called.</summary>
        public SurfaceWearSettings SurfaceWear { get; private set; } = SurfaceWearSettings.Default;

        public GameConfig WithSurfaceWear(SurfaceWearSettings surfaceWear)
        {
            SurfaceWear = surfaceWear ?? throw new ArgumentNullException(nameof(surfaceWear));
            return this;
        }

        /// <summary>From <c>WaterWaves.json</c>; defaults until <see cref="WithWaterWaves"/> is called.</summary>
        public WaterWavesSettings WaterWaves { get; private set; } = new WaterWavesSettings();

        public GameConfig WithWaterWaves(WaterWavesSettings waves)
        {
            WaterWaves = waves ?? throw new ArgumentNullException(nameof(waves));
            return this;
        }

        /// <summary>From <c>Water.json</c>; defaults until <see cref="WithWater"/> is called.</summary>
        public WaterSettings Water { get; private set; } = new WaterSettings();

        public GameConfig WithWater(WaterSettings water)
        {
            Water = water ?? throw new ArgumentNullException(nameof(water));
            return this;
        }

        /// <summary>From <c>Lighting.json</c>; golden hour until <see cref="WithLighting"/> is called.</summary>
        public MatchLightingSettings Lighting { get; private set; } = MatchLightingSettings.Default;

        public GameConfig WithLighting(MatchLightingSettings lighting)
        {
            Lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            return this;
        }

        /// <summary>From <c>BuildingVariation.json</c>; off until <see cref="WithBuildingVariation"/> is called.</summary>
        public BuildingVariationSettings BuildingVariation { get; private set; } = BuildingVariationSettings.Off;

        public GameConfig WithBuildingVariation(BuildingVariationSettings variation)
        {
            BuildingVariation = variation ?? throw new ArgumentNullException(nameof(variation));
            return this;
        }

        /// <summary>From <c>RuinedHouses.json</c>; none until <see cref="WithRuinedHouses"/> is called.</summary>
        public RuinedHousesSettings RuinedHouses { get; private set; } = RuinedHousesSettings.Off;

        public GameConfig WithRuinedHouses(RuinedHousesSettings ruinedHouses)
        {
            RuinedHouses = ruinedHouses ?? throw new ArgumentNullException(nameof(ruinedHouses));
            return this;
        }

        /// <summary>From <c>Wind.json</c>; defaults until <see cref="WithWind"/> is called.</summary>
        public WindSettings Wind { get; private set; } = new WindSettings();

        public GameConfig WithWind(WindSettings wind)
        {
            Wind = wind ?? throw new ArgumentNullException(nameof(wind));
            return this;
        }

        /// <summary>From <c>Ivy.json</c>; defaults until <see cref="WithIvy"/> is called.</summary>
        public IvySettings Ivy { get; private set; } = new IvySettings();

        public GameConfig WithIvy(IvySettings ivy)
        {
            Ivy = ivy ?? throw new ArgumentNullException(nameof(ivy));
            return this;
        }

        /// <summary>From <c>StreetDetail.json</c>; defaults until <see cref="WithStreetDetail"/> is called.</summary>
        public StreetDetailSettings StreetDetail { get; private set; } = new StreetDetailSettings().Disabled();

        public GameConfig WithStreetDetail(StreetDetailSettings streetDetail)
        {
            StreetDetail = streetDetail ?? throw new ArgumentNullException(nameof(streetDetail));
            return this;
        }

        /// <summary>From <c>GroundWear.json</c>; defaults until <see cref="WithGroundWear"/> is called.</summary>
        public GroundWearSettings GroundWear { get; private set; } = new GroundWearSettings();

        public GameConfig WithGroundWear(GroundWearSettings groundWear)
        {
            GroundWear = groundWear ?? throw new ArgumentNullException(nameof(groundWear));
            return this;
        }

        /// <summary>From <c>Remains.json</c>; nothing lies about until <see cref="WithRemains"/> is called.</summary>
        public RemainsSettings Remains { get; private set; } = new RemainsSettings();

        public GameConfig WithRemains(RemainsSettings remains)
        {
            Remains = remains ?? throw new ArgumentNullException(nameof(remains));
            return this;
        }

        /// <summary>From <c>OpenGround.json</c>; defaults until <see cref="WithOpenGround"/> is called.</summary>
        public OpenGroundSettings OpenGround { get; private set; } = new OpenGroundSettings();

        public GameConfig WithOpenGround(OpenGroundSettings openGround)
        {
            OpenGround = openGround ?? throw new ArgumentNullException(nameof(openGround));
            return this;
        }

        /// <summary>From <c>Vegetation.json</c>; defaults until <see cref="WithVegetation"/> is called.</summary>
        public VegetationSettings Vegetation { get; private set; } = new VegetationSettings();

        public GameConfig WithVegetation(VegetationSettings vegetation)
        {
            Vegetation = vegetation ?? throw new ArgumentNullException(nameof(vegetation));
            return this;
        }

        /// <summary>From <c>Climbers.json</c>; none until <see cref="WithOvergrowth"/> is called.</summary>
        public ClimberSettings Climbers { get; private set; } = new ClimberSettings().Enabled(false);

        /// <summary>From <c>Meadow.json</c>; none until <see cref="WithOvergrowth"/> is called.</summary>
        public MeadowSettings Meadow { get; private set; } = new MeadowSettings().Enabled(false);

        public GameConfig WithOvergrowth(ClimberSettings climbers, MeadowSettings meadow)
        {
            Climbers = climbers ?? throw new ArgumentNullException(nameof(climbers));
            Meadow = meadow ?? throw new ArgumentNullException(nameof(meadow));
            return this;
        }

        /// <summary>From <c>Mist.json</c>; no mist until <see cref="WithMist"/> is called.</summary>
        public MistSettings Mist { get; private set; } = new MistSettings().Enabled(false);

        public GameConfig WithMist(MistSettings mist)
        {
            Mist = mist ?? throw new ArgumentNullException(nameof(mist));
            return this;
        }

        /// <summary>From <c>AirLife.json</c>; none until <see cref="WithAirLife"/> is called.</summary>
        public AirLifeSettings AirLife { get; private set; } = new AirLifeSettings().Enabled(false);

        public GameConfig WithAirLife(AirLifeSettings airLife)
        {
            AirLife = airLife ?? throw new ArgumentNullException(nameof(airLife));
            return this;
        }

        /// <summary>From <c>CloudShadows.json</c>; none until <see cref="WithCloudShadows"/> is called.</summary>
        public CloudShadowSettings CloudShadows { get; private set; } = new CloudShadowSettings().Enabled(false);

        public GameConfig WithCloudShadows(CloudShadowSettings cloudShadows)
        {
            CloudShadows = cloudShadows ?? throw new ArgumentNullException(nameof(cloudShadows));
            return this;
        }

        /// <summary>From <c>Woodland.json</c>; no woods until <see cref="WithWoodland"/> is called.</summary>
        public WoodlandSettings Woodland { get; private set; } = new WoodlandSettings().Enabled(false);

        public GameConfig WithWoodland(WoodlandSettings woodland)
        {
            Woodland = woodland ?? throw new ArgumentNullException(nameof(woodland));
            return this;
        }

        /// <summary>From <c>BuildingWear.json</c>; defaults until <see cref="WithBuildingWear"/> is called.</summary>
        public BuildingWearSettings BuildingWear { get; private set; } = new BuildingWearSettings().Disabled();

        public GameConfig WithBuildingWear(BuildingWearSettings buildingWear)
        {
            BuildingWear = buildingWear ?? throw new ArgumentNullException(nameof(buildingWear));
            return this;
        }

        /// <summary>From <c>Skyline.json</c>; defaults until <see cref="WithSkyline"/> is called.</summary>
        public SkylineSettings Skyline { get; private set; } = new SkylineSettings().Disabled();

        public GameConfig WithSkyline(SkylineSettings skyline)
        {
            Skyline = skyline ?? throw new ArgumentNullException(nameof(skyline));
            return this;
        }

        /// <summary>The graphics menu's presets from <c>Graphics.json</c>; a single default until <see cref="WithGraphicsPresets"/> is called.</summary>
        public GraphicsPresets GraphicsPresets { get; private set; } = GraphicsPresets.Fallback;

        public GameConfig WithGraphicsPresets(GraphicsPresets graphicsPresets)
        {
            GraphicsPresets = graphicsPresets ?? throw new ArgumentNullException(nameof(graphicsPresets));
            return this;
        }

        /// <summary>From <c>PhotoTour.json</c> when the exe is started with <c>-photoTour</c>; off otherwise.</summary>
        public PhotoTourSettings PhotoTour { get; private set; } = PhotoTourSettings.Off;

        public GameConfig WithPhotoTour(PhotoTourSettings photoTour)
        {
            PhotoTour = photoTour ?? throw new ArgumentNullException(nameof(photoTour));
            return this;
        }

        /// <summary>The difficulty this match was set up with, and the pick for the next; null until <see cref="WithDifficulty"/> is called.</summary>
        public DifficultyChoice Difficulty { get; private set; }

        public GameConfig WithDifficulty(DifficultyChoice difficulty)
        {
            Difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            return this;
        }

        /// <summary>On when the exe is started with <c>-playtest</c>; off otherwise.</summary>
        public PlaytestSettings Playtest { get; private set; } = PlaytestSettings.Off;

        public GameConfig WithPlaytest(PlaytestSettings playtest)
        {
            Playtest = playtest ?? throw new ArgumentNullException(nameof(playtest));
            return this;
        }

        /// <summary>From <c>SightCones.json</c>; defaults until <see cref="WithSightCones"/> is called.</summary>
        public SightConeSettings SightCones { get; private set; } = new SightConeSettings();

        public GameConfig WithSightCones(SightConeSettings sightCones)
        {
            SightCones = sightCones ?? throw new ArgumentNullException(nameof(sightCones));
            return this;
        }

        /// <summary>From <c>Pharmacy.json</c>; switched off until <see cref="WithPharmacy"/> is called.</summary>
        public PharmacySettings Pharmacy { get; private set; } = new PharmacySettings().SwitchedTo(false);

        public GameConfig WithPharmacy(PharmacySettings pharmacy)
        {
            Pharmacy = pharmacy ?? throw new ArgumentNullException(nameof(pharmacy));
            return this;
        }

        public GameConfig WithAudio(AudioSettings audio)
        {
            Audio = audio ?? throw new ArgumentNullException(nameof(audio));
            return this;
        }
    }
}

using System;
using System.Collections.Generic;
using Stilargo.Core.Capture;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Healing;
using Stilargo.Core.Hud;
using Stilargo.Core.Intel;
using Stilargo.Core.Income;
using Stilargo.Core.Interiors;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Selection;
using Stilargo.Core.Territory;
using Stilargo.Core.Training;
using Stilargo.Gameplay.Capture;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Intel;
using Stilargo.Gameplay.Recruitment;
using Stilargo.Gameplay.Training;
using Stilargo.Gameplay.Selection;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;

namespace Stilargo.Gameplay.Fortification
{
    /// <summary>
    /// Wires claim, fortify and house income: the player claims buildings the squad is garrisoned in, spends money on
    /// fortifications from <c>Fortification.json</c> and earns income per house from <c>Income.json</c>. List it after <see cref="WorldInstaller"/> (wallet, drop-off,
    /// fog) and <see cref="CoverGarrisonInstaller"/> (buildings).
    /// </summary>
    public sealed class FortificationInstaller : Installer
    {
        [SerializeField] private WorldInstaller _world;
        [SerializeField] private CoverGarrisonInstaller _garrisons;
        [SerializeField] private CombatInstaller _combat;
        [SerializeField] private Material _selectionOutlineMaterial;
        [SerializeField] private TurretBattery _turretBattery;
        [SerializeField] private TurretTracerView _tracerView;
        [SerializeField] private FortificationView _fortificationView;

        private const string OutlineName = "Selected Building Outline";
        private const string HighlighterName = "Pointer Highlight";
        private const string HighlightShaderPath = "SelectionHighlight";

        // Kept so the drop-off keeps following the player's base for the whole match.
        private BaseDropOff _baseDropOff;
        private BuildingClickSelection _buildingClicks;

        /// <summary>The building the player clicked on; null until <see cref="Install"/> has run.</summary>
        public BuildingSelection BuildingSelection { get; private set; }

        /// <summary>The roof guns of the player's houses; they fire once fortifications are built.</summary>
        public TurretBattery Turrets => _turretBattery;

        /// <summary>Every house either team has claimed; null until <see cref="Install"/> has run.</summary>
        public HouseLedger Ledger { get; private set; }

        /// <summary>The player's (Blue) houses; null until <see cref="Install"/> has run. Step 10 reads the houses from it.</summary>
        public HouseClaim Claim { get; private set; }

        /// <summary>Who holds which block and which houses are connected; null until <see cref="Install"/> has run.</summary>
        public TerritoryMap Territory { get; private set; }

        /// <summary>Block bonuses and isolation penalties for both sides; null until <see cref="Install"/> has run.</summary>
        public TerritoryEffects TerritoryEffects { get; private set; }

        /// <summary>What held churches, schools and taverns give each side; null until <see cref="Install"/> has run.</summary>
        public LandmarkPerks LandmarkPerks { get; private set; }

        /// <summary>The cover and garrison installer this one builds on; its buildings are what teams claim.</summary>
        public CoverGarrisonInstaller Garrisons => _garrisons;

        /// <summary>Trains the player's recruits; null until <see cref="Install"/> has run.</summary>
        public Barracks PlayerBarracks { get; private set; }

        /// <summary>What the player's team knows about building owners; null until <see cref="Install"/> has run.</summary>
        public OwnershipIntel PlayerOwnership { get; private set; }

        /// <summary>What the rival's team knows about building owners; null until <see cref="Install"/> has run.</summary>
        public OwnershipIntel RivalOwnership { get; private set; }

        /// <summary>Searching and claim rules for both teams; null until <see cref="Install"/> has run.</summary>
        public BuildingCapture Capture { get; private set; }

        /// <summary>What the HUD shows and does for claiming and buying; null until <see cref="Install"/> has run.</summary>
        public FortifyMenu FortifyMenu { get; private set; }

        /// <summary>The HUD's status, rooms and territory of the focused building; null until <see cref="Install"/> has run.</summary>
        public BuildingReport BuildingReport { get; private set; }

        /// <summary>Houses set up as training buildings, for both teams; null until <see cref="Install"/> has run.</summary>
        public TrainingGrounds TrainingGrounds { get; private set; }

        /// <summary>The training toggle for the player's selected house; null until <see cref="Install"/> has run.</summary>
        public TrainingMenu TrainingMenu { get; private set; }

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ValidateReferences();
            FortificationSettings settings = context.Config.Fortifications;
            var layout = new FortificationSlotLayout(_world.CityLayout.CellSize);
            Ledger = new HouseLedger(settings, layout);
            _combat.ConnectHouses(Ledger);
            Capture = CreateCapture(context.Config.Capture, context.Config.Interiors);
            Claim = new HouseClaim(Team.Blue, Ledger).WithClaimPermit(Capture);
            _baseDropOff = new BaseDropOff(Claim, _world.ScavengingArea.DropOff);
            InstallTerritory(context.Config.Territory);
            FortificationShop shop = new FortificationShop(_world.Wallet, settings.Definitions).WithPermit(TerritoryEffects);

            _turretBattery.Construct(Ledger, new TurretSides(_combat.LiveEnemyUnits, _combat.LivePlayerUnits), _world);
            _tracerView.Construct(_turretBattery);
            _fortificationView.Construct(Ledger);

            BuildingSelection = new BuildingSelection();
            InstallBuildingSelection();
            InstallPointerHighlight(context);
            var target = new ClaimTarget(Claim, new ClaimCandidatePicker(_garrisons.Garrisons.Buildings), BuildingSelection);
            FortifyMenu = new FortifyMenu(target, shop, CreateUpkeepMenu(target, context.Config.HouseIncome))
                .WithCaptureReport(new CaptureReport(Capture))
                .WithSearchOrders(Capture);
            InstallIntel(context.Config.Intel);
            FortifyMenu.WithOwnerReport(new OwnerReport(PlayerOwnership));
            var territoryReport = new TerritoryReport(Territory, TerritoryEffects, context.Config.Territory);
            BuildingReport = new BuildingReport(target, Capture, territoryReport)
                .WithOwnershipIntel(PlayerOwnership)
                .WithRoomSearchText(context.Config.RoomSearchText);
            PlayerBarracks = CreateBarracks(context.Config.Recruit);
            InstallTraining(context.Config.Training, target);

            // Added here rather than in the scene, like the income ticker, so the scene needs no regenerating.
            gameObject.AddComponent<HouseRestTicker>().Construct(new HouseRest(Ledger, context.Config.Healing));
        }

        // Owners are information: each team learns them by looking; the player also keeps last-known enemy markers.
        // The views and ticker are added here rather than in the scene, so the scene needs no regenerating.
        private void InstallIntel(IntelSettings settings)
        {
            IReadOnlyList<GarrisonBuilding> buildings = _garrisons.Garrisons.Buildings;
            PlayerOwnership = new OwnershipIntel(Team.Blue, settings, new VisibilityGridQuery(_world.VisibilityGrid)).Track(Ledger, buildings);
            RivalOwnership = new OwnershipIntel(Team.Red, settings, new VisibilityGridQuery(_world.RivalVisibilityGrid)).Track(Ledger, buildings);
            var sightings = new LastKnownSightings(settings, new VisibilityGridQuery(_world.VisibilityGrid), new EnemyUnitSources(_combat.EnemyTargets));

            IntelTicker ticker = gameObject.AddComponent<IntelTicker>();
            ticker.Construct(sightings);
            ticker.Watch(PlayerOwnership, new TeamObservers(_combat.LivePlayerUnits));
            ticker.Watch(RivalOwnership, new TeamObservers(_combat.LiveEnemyUnits));
            gameObject.AddComponent<LastKnownMarkerView>().Construct(sightings);
            gameObject.AddComponent<OwnerMarkerView>().Construct(PlayerOwnership, buildings);
        }

        // Both teams search and claim by the same rules; the rival installer adds its sight and wallet.
        private BuildingCapture CreateCapture(CaptureSettings settings, InteriorSettings interiors)
        {
            var plannedInteriors = new PlannedInteriors(new InteriorPlanner(interiors));
            BuildingCapture capture = new BuildingCapture(settings, plannedInteriors, new GarrisonOccupantTeams())
                .Track(_garrisons.Garrisons.Buildings)
                .WatchLedger(Ledger)
                .WithSight(Team.Blue, new VisibilityGridQuery(_world.VisibilityGrid))
                .WithLootWallet(Team.Blue, _world.Wallet)
                .RequireSearchOrders(Team.Blue);
            gameObject.AddComponent<CaptureTicker>().Construct(capture);
            return capture;
        }

        private void InstallTraining(TrainingSettings settings, ClaimTarget target)
        {
            TrainingGrounds = new TrainingGrounds(settings, _combat.SkillProgression, new GarrisonedSoldiers());
            _garrisons.SlotBonusScale.Use(TrainingGrounds);
            TrainingMenu = new TrainingMenu(target, TrainingGrounds);
            gameObject.AddComponent<TrainingTicker>().Construct(TrainingGrounds);
        }

        // The rival installer tracks its own base on the same map.
        private void InstallTerritory(TerritorySettings settings)
        {
            int linkGapCells = (int)Math.Floor(settings.BlockLinkGapMetres / _world.CityLayout.CellSize);
            var blocks = new TerritoryBlocks(_world.CityLayout.Blocks, _garrisons.Garrisons.Buildings, linkGapCells);
            Territory = new TerritoryMap(blocks, Ledger);
            Territory.TrackBase(Claim);
            LandmarkPerks = new LandmarkPerks(new LandmarkHoldings(Ledger), settings.Landmarks);
            TerritoryEffects = new TerritoryEffects(Territory, settings, LandmarkPerks);
            _garrisons.BuildingBonus.Use(TerritoryEffects);
            _combat.SkillProgression.WithModifier(LandmarkPerks);
        }

        // Recruits report at the player's base, or where the squad entered the map while there is none.
        private Barracks CreateBarracks(RecruitSettings settings)
        {
            System.Numerics.Vector3 entry = WorldVectorConversion.ToNumerics(_world.PlayerEntry);
            var spawner = new RecruitSpawner(
                _combat.LivePlayerUnits,
                () => Claim.House == null ? entry : Claim.House.Position,
                position => _combat.SoldierByUnit[_combat.RecruitPlayerUnit(position)]);
            var outfitter = new RecruitOutfitter(settings, new SystemRandomSource());
            Barracks barracks = new Barracks(_world.Wallet, spawner, outfitter, settings).WithCostModifier(new TeamRecruitCost(LandmarkPerks, Team.Blue));
            gameObject.AddComponent<BarracksTicker>().Construct(barracks);
            return barracks;
        }

        /// <summary>The outline under the pointer; null until <see cref="Install"/>.</summary>
        public PointerHighlighter Highlighter { get; private set; }

        private void OnDestroy()
        {
            if (_buildingClicks != null)
            {
                _buildingClicks.Dispose();
            }
        }

        // The outline is added here rather than in the scene, like the income ticker below.
        private void InstallBuildingSelection()
        {
            _buildingClicks = new BuildingClickSelection(_combat.SelectionController, _garrisons.Garrisons, BuildingSelection);
            var outline = new GameObject(OutlineName, typeof(LineRenderer));
            outline.transform.SetParent(transform, false);
            outline.AddComponent<BuildingSelectionView>().Construct(BuildingSelection, _world.CityLayout.CellSize, _selectionOutlineMaterial);
        }

        // Added here rather than in the scene, so the scene needs no regenerating. The shader sits in a Resources folder
        // because nothing in the scene references it, and the build would otherwise leave it out.
        private void InstallPointerHighlight(GameContext context)
        {
            Shader shader = Resources.Load<Shader>(HighlightShaderPath);
            if (shader == null)
            {
                throw new InvalidOperationException($"The highlight shader is missing from Resources/{HighlightShaderPath}.");
            }

            SelectionController controller = _combat.SelectionController;
            var picker = new HoverPicker(controller.ViewCamera, _garrisons.Garrisons, _world.City.BuildingModelsByPlot);
            var setup = new PointerHighlightSetup(context.PlayerInput, controller, BuildingSelection)
                .WithLook(picker, context.Config.Highlight, shader);
            if (_combat.HouseInteractions != null)
            {
                setup.WithInteractions(_combat.HouseInteractions);
            }

            var highlighter = new GameObject(HighlighterName);
            highlighter.transform.SetParent(transform, false);
            Highlighter = highlighter.AddComponent<PointerHighlighter>();
            Highlighter.Construct(setup);
        }

        // The ticker is added here rather than in the scene, so the scene needs no regenerating for it.
        private UpkeepMenu CreateUpkeepMenu(ClaimTarget target, HouseIncomeSettings incomeSettings)
        {
            var income = new HouseIncome(Claim, incomeSettings, _world.Wallet);
            income.Rate.WithModifier(TerritoryEffects);
            gameObject.AddComponent<HouseIncomeTicker>().Construct(income);
            return new UpkeepMenu(target, income, new HouseRepair(incomeSettings, _world.Wallet));
        }

        private void ValidateReferences()
        {
            if (_world == null || _garrisons == null || _combat == null || _turretBattery == null || _tracerView == null
                || _fortificationView == null || _selectionOutlineMaterial == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(FortificationInstaller)} on '{name}' needs a world, garrisons, combat, turrets, all views and an outline material assigned.");
            }

            if (_world.ScavengingArea == null || _garrisons.Garrisons == null)
            {
                throw new InvalidOperationException(
                    $"List {nameof(WorldInstaller)} and {nameof(CoverGarrisonInstaller)} before {nameof(FortificationInstaller)}.");
            }
        }
    }
}

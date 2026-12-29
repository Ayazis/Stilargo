using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.Economy;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Rendering;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Scavenging;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fog;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Scavenging;
using UnityEngine;

namespace Stilargo.Gameplay.World
{
    /// <summary>
    /// Wires FL's side of the game: generates the canal town (and where each side's soldiers enter), sets up fog of war over it and scatters loot for
    /// scavenging. List it before installers that need <see cref="VisibilityGrid"/> or
    /// <see cref="ScavengingArea"/>, because those exist only after <see cref="Install"/> has run.
    /// </summary>
    public sealed class WorldInstaller : Installer
    {
        private const float CellCentre = 0.5f;

        [SerializeField] private int _seed;
        [SerializeField] private CitySpawner _citySpawner;
        [SerializeField] private FogOverlay _fogOverlay;
        [SerializeField] private FogTicker _fogTicker;
        [SerializeField] private LootConfigAsset _lootConfig;
        [SerializeField] private LootCacheSpawner _lootCacheSpawner;
        [SerializeField] private Transform _dropOffPoint;
        [SerializeField] private float _scavengeReach = 2.5f;

        public CityLayout CityLayout { get; private set; }

        /// <summary>Ground point on the west map edge where the player's soldiers enter; also their drop-off.</summary>
        public Vector3 PlayerEntry { get; private set; }

        /// <summary>Ground point on the east map edge where the rival's soldiers enter.</summary>
        public Vector3 RivalEntry { get; private set; }

        /// <summary>The player's fog of war.</summary>
        public VisibilityGrid VisibilityGrid { get; private set; }

        /// <summary>
        /// The rival's fog of war: only its own units and turrets fill it, so the AI sees no more than the player
        /// would in its place. It is never drawn.
        /// </summary>
        public VisibilityGrid RivalVisibilityGrid { get; private set; }

        /// <summary>The fog of war on screen: the player's, or both sides' while the AI plays both. Only for visuals.</summary>
        public ShownFog ShownFog { get; private set; }

        /// <summary><see cref="ShownFog"/> for units: also hides those on a floor a house's cutaway has taken away.</summary>
        public CutawayFog UnitFog { get; private set; }

        /// <summary>Draws <see cref="ShownFog"/> over the picture.</summary>
        public FogOverlay FogOverlay => _fogOverlay;

        public Wallet Wallet { get; private set; }

        public ScavengingArea ScavengingArea { get; private set; }

        /// <summary>The seed the town was generated from; atmosphere detail uses it too, so a town always looks the same.</summary>
        public int Seed => _seed;

        /// <summary>The spawner that built the town; null-safe after <see cref="Install"/>.</summary>
        public CitySpawner City => _citySpawner;

        /// <summary>The walkable start house the match opens in; null until installed.</summary>
        public StartHouse StartHouse => _citySpawner.StartHouse;

        /// <summary>The walkable pharmacy of the scenario; null in a normal match.</summary>
        public StartHouse Pharmacy => _citySpawner.Pharmacy;

        /// <summary>Every house soldiers can walk into, the start house first; null until installed.</summary>
        public WalkableHouses Houses { get; private set; }

        /// <summary>The doors of every walkable house, the start house's first; null in AI vs AI, where the opening is skipped and every doorway stays open.</summary>
        public HouseDoors Doors { get; private set; }

        /// <summary>Where the city's roof tiles are, so roof turrets sit on them; null until installed.</summary>
        public RoofHeights Roofs => _citySpawner.Roofs;

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (CityLayout != null)
            {
                throw new InvalidOperationException($"{nameof(WorldInstaller)} is already installed.");
            }

            RequireReferences();
            InstallCity(context.Config);
            InstallFog(context.Config);
            InstallScavenging(context.Config.Economy, context.Config.Capture);
        }

        private void InstallCity(GameConfig config)
        {
            TownSettings town = config.Town;
            DistrictSettings district = config.District;
            CanalTown canalTown = new CanalTownGenerator(_seed, town.CanalTown).Generate();
            CityLayout = new PlotUsePlanner(district).Plan(canalTown.Layout, _seed);
            PlayerEntry = GroundPointOf(canalTown.PlayerEntry);
            RivalEntry = GroundPointOf(canalTown.RivalEntry);
            _dropOffPoint.position = new Vector3(PlayerEntry.x, _dropOffPoint.position.y, PlayerEntry.z);
            List<StreetProp> streetProps = new StreetFurniturePlanner(town.StreetLife).Plan(CityLayout, _seed);
            _citySpawner.UseShowcaseCopies(config.PhotoTour.ShowcaseCopies);
            CityPlan plan = new CityPlan(CityLayout, streetProps, canalTown)
                .WithVegetation(config.Vegetation)
                .WithOpenGround(config.OpenGround)
                .WithGroundWear(config.GroundWear, _seed)
                .WithIvy(config.Ivy)
                .WithRuinedHouses(config.RuinedHouses)
                .WithStartHouse(HousePlanOf(config, config.StartHouse, _seed));
            if (config.Pharmacy.IsEnabled)
            {
                canalTown.Canal.WithFerries(config.Pharmacy.Crossing);
                PharmacyBuildingSettings pharmacy = config.Pharmacy.Building;
                plan.WithPharmacy(HousePlanOf(config, pharmacy.BasedOn(config.StartHouse), pharmacy.Seed), pharmacy.MinDistanceMetres)
                    .WithWay(config.Pharmacy.Way);
            }

            _citySpawner.Construct(plan, config.Water, config.BuildingVariation);
            Houses = new WalkableHouses(new[] { StartHouse, Pharmacy });
        }

        private static StartHouseBlueprint HousePlanOf(GameConfig config, StartHouseSettings house, int seed)
        {
            InteriorLayout layout = new InteriorLayoutPlanner(house, config.Interiors).Plan(seed);
            return new StartHouseBlueprint(layout, house, config.StartHouseLook)
                .WithWear(config.StartHouseWear)
                .WithDressing(config.RoomDressing, new RoomDressingPlanner(config.RoomDressing, house, config.StartHouseLook).Plan(layout, seed));
        }

        private Vector3 GroundPointOf(GridPosition cell)
        {
            return new Vector3((cell.X + CellCentre) * CityLayout.CellSize, 0f, (cell.Y + CellCentre) * CityLayout.CellSize);
        }

        // The fog grid splits each city cell into finer fog cells, so revealed edges look round instead of blocky,
        // while each fog cell still lines up inside one street or plot. Buildings block its view.
        private void InstallFog(GameConfig config)
        {
            VisionSettings vision = config.Vision;
            var buildings = new SubdividedSightBlocker(new CitySkyline(CityLayout, _citySpawner.StoreyHeightMetres), vision.FogCellsPerCityCell);
            var blocker = new ThicketSightBlocker(
                buildings, _citySpawner.Thickets, config.Pharmacy.Way.ThicketHeightMetres, CityLayout.CellSize / vision.FogCellsPerCityCell);
            VisibilityGrid = CreateFogGrid(vision.FogCellsPerCityCell, blocker);
            RivalVisibilityGrid = CreateFogGrid(vision.FogCellsPerCityCell, blocker);
            ShownFog = new ShownFog(VisibilityGrid, RivalVisibilityGrid);
            UnitFog = CreateUnitFog();
            _fogOverlay.Construct(ShownFog, vision);
            if (config.PhotoTour.IsRemainsYardShown)
            {
                _fogOverlay.ShowOutside();
            }

            if (StartHouse != null && !config.AiVsAi.IsEnabled)
            {
                HangDoors(config);
                foreach (StartHouse house in Houses.All)
                {
                    LookInside(house);
                }
            }

            _fogTicker.Construct(vision, VisibilityGrid, RivalVisibilityGrid);
        }

        // Each house rolls its own shut doors, so the pharmacy doesn't change the start house's.
        private void HangDoors(GameConfig config)
        {
            Doors = new HouseDoors(Houses.All.Select(house => new DoorSite(house.Layout, house.Frame.SpotOf)).ToList(), config.Doors);
            Doors.ShutInsideDoors(StartHouse.Layout, new SystemRandomSource(_seed));
            if (Pharmacy != null)
            {
                Doors.ShutInsideDoors(Pharmacy.Layout, new SystemRandomSource(config.Pharmacy.Building.Seed));
            }

            foreach (StartHouse house in Houses.All)
            {
                house.Parts.BindDoors(Doors);
            }

            if (config.PhotoTour.IsDoorShowcase)
            {
                ShowcaseDoors();
            }
        }

        private void LookInside(StartHouse house)
        {
            StartHouseFrame frame = house.Frame;
            var origin = new WorldPoint(frame.Origin.x, frame.LevelHeight(0), frame.Origin.z);
            var sight = new InteriorSight(house.Layout, house.Settings, origin).WithDoors(Doors).WithHoles(house.Parts.Holes);
            VisibilityGrid.UseInterior(sight);
            RivalVisibilityGrid.UseInterior(sight);
            _fogOverlay.ShowInterior(VisibilityGrid.Interiors[VisibilityGrid.Interiors.Count - 1], house);
        }

        private CutawayFog CreateUnitFog()
        {
            var fog = new CutawayFog(ShownFog, point => Houses.IsCutAwayAt(new Vector3(point.X, point.Y, point.Z)));
            Houses.ViewedFloorChanged += fog.Recheck;
            return fog;
        }

        private VisibilityGrid CreateFogGrid(int split, ISightBlocker blocker)
        {
            var grid = new VisibilityGrid(CityLayout.Width * split, CityLayout.Height * split, CityLayout.CellSize / split);
            grid.UseSightBlocker(blocker);
            return grid;
        }

        // Searching buildings now turns up loot too, so only a share of the street caches is placed.
        private void InstallScavenging(EconomySettings economy, CaptureSettings capture)
        {
            Wallet = new Wallet();
            if (economy.StartingMoney > 0)
            {
                Wallet.Deposit(economy.StartingMoney);
            }

            Vector3 home = _dropOffPoint.position;
            DropOff dropOff = new DropOff(new WorldPoint(home.x, home.z), Wallet);
            LootConfig lootConfig = _lootConfig.ToConfig();
            lootConfig.CacheCount = capture.StreetCachesOutOf(lootConfig.CacheCount);
            IReadOnlyList<LootCache> caches = new LootPlacer(_seed, lootConfig).Place(CityLayout);
            ScavengingArea = new ScavengingArea(caches, dropOff, _scavengeReach);
            _lootCacheSpawner.Construct(caches, ShownFog);
        }

        private void RequireReferences()
        {
            if (_citySpawner == null || _fogOverlay == null || _fogTicker == null
                || _lootConfig == null || _lootCacheSpawner == null || _dropOffPoint == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(WorldInstaller)} needs every city, fog and scavenging reference assigned.");
            }
        }

        // So a tour can shoot every door look, and aim its shots from the logged positions.
        private void ShowcaseDoors()
        {
            foreach (string line in DoorShowcase.Apply(Doors))
            {
                Debug.Log($"[PhotoTour] Start house {line}");
            }
        }
    }
}

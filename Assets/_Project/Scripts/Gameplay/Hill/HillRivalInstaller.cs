using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Fog;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hill;
using Stilargo.Core.Hud;
using Stilargo.Core.Income;
using Stilargo.Core.Intel;
using Stilargo.Core.Match;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Rival;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Scavenging;
using Stilargo.Core.Territory;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fortification;
using Stilargo.Gameplay.Garrison;
using Stilargo.Gameplay.Recruitment;
using Stilargo.Gameplay.Rival;
using Stilargo.Gameplay.Scenarios;
using Stilargo.Gameplay.Scenarios.Playtest;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Hill
{
    /// <summary>
    /// Wires the hill from <c>Hill.json</c>, the win/lose referee and the AI rival. The rival plays by the player's
    /// rules: it sees only through its own fog of war, starts with the same money, earns income from its houses and
    /// pays the player's prices for recruits, fortifications and repairs. List it after the world, combat, cover and
    /// fortification installers.
    /// </summary>
    public sealed class HillRivalInstaller : Installer
    {
        private const string PlayerSideName = "Blue";
        private const string RivalSideName = "Red";

        [SerializeField] private WorldInstaller _world;
        [SerializeField] private CombatInstaller _combat;
        [SerializeField] private FortificationInstaller _fortifications;
        [SerializeField] private CombatUnit[] _enemies;
        [SerializeField] private HillZoneView _zoneView;
        [SerializeField] private MatchLoop _matchLoop;
        [SerializeField] private MatchEndPause _endPause;

        // Kept so the rival's drop-off keeps following its base for the whole match.
        private BaseDropOff _rivalDropOff;
        private RivalSettings _settings;
        private RivalSquad _squad;

        /// <summary>Null until <see cref="Install"/>. Step 11's UI reads hill state and hold time from it.</summary>
        public HillControl Hill { get; private set; }

        /// <summary>Null until <see cref="Install"/>. Raises <see cref="MatchReferee.Decided"/> on win or lose.</summary>
        public MatchReferee Referee { get; private set; }

        /// <summary>What decides win or lose: the referee, or the scenario when one runs. Null until <see cref="Install"/>.</summary>
        public IMatchDecision Decision { get; private set; }

        /// <summary>The Pharmacy scenario; null in a normal match.</summary>
        public PharmacyScenario Pharmacy { get; private set; }

        /// <summary>Null until <see cref="Install"/>. Its current strategy says what the rival is doing.</summary>
        public RivalBrain Rival { get; private set; }

        /// <summary>The rival's style and difficulty; null until <see cref="Install"/>.</summary>
        public AiCommanderProfile RivalProfile { get; private set; }

        /// <summary>The style and difficulty of the AI for the player's side; null until <see cref="Install"/>.</summary>
        public AiCommanderProfile PlayerAiProfile { get; private set; }

        /// <summary>Hands the player's side to the AI and back; null until <see cref="Install"/>.</summary>
        public AiVsAiSwitch AiVsAi { get; private set; }

        /// <summary>The HUD's top-bar match lines and result; null until <see cref="Install"/>.</summary>
        public MatchReport MatchReport { get; private set; }

        /// <summary>The rival's (Red) houses; null until <see cref="Install"/>.</summary>
        public HouseClaim RivalClaim { get; private set; }

        /// <summary>The rival's money: starting money, loot and house income.</summary>
        public Wallet RivalWallet { get; } = new Wallet();

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ValidateReferences();
            HillSettings hillSettings = context.Config.Hill;
            _settings = context.Config.Rival;
            RequireSquadFits(_settings);

            Hill = new HillControl(new HillZone(CenterOf(hillSettings), hillSettings.RadiusMetres), hillSettings);
            HouseLedger ledger = _fortifications.Ledger;
            LetBothTeamsTargetHouses(ledger);
            var territory = new TerritoryShare(ledger, _fortifications.Garrisons.Garrisons.Buildings.Count);
            Referee = new MatchReferee(territory, new MatchClock(context.Config.Match), _fortifications.Claim);
            RivalClaim = new HouseClaim(Team.Red, ledger).WithClaimPermit(_fortifications.Capture);
            _fortifications.Capture
                .WithSight(Team.Red, new VisibilityGridQuery(_world.RivalVisibilityGrid))
                .WithLootWallet(Team.Red, RivalWallet);
            _fortifications.Territory.TrackBase(RivalClaim);
            FundRival(context.Config);

            RivalWorld world = CreateRivalWorld();
            RivalProfile = new AiCommanderProfile(world, context.Config.AiProfiles, context.Config.AiProfiles.RivalStart);
            Rival =new RivalBrain(world, new RivalStrategySet(), CreateQuartermaster(context.Config, world));
            context.Recruits.EnemyUnitJoined += enemy => _squad.Add(CreateRivalUnit(enemy));
            Rival.Start();

            HillMatch match = new HillMatch(Hill, Rival, Referee);
            InstallHill(context, match, hillSettings);
            InstallAiVsAi(context, match);
            Decision = Referee;
            if (context.Config.Pharmacy.IsEnabled)
            {
                StartPharmacy(context);
            }
            else
            {
                _matchLoop.Construct(match, _combat.LivePlayerUnits, _combat.LiveEnemyUnits);
            }

            MatchReport = new MatchReport(Referee, Hill, Rival)
                .WithOwnershipIntel(_fortifications.PlayerOwnership)
                .WithAiVsAi(AiVsAi, AiVsAi.Commander);
            _endPause.Construct(Decision);
        }

        // The scenario has no rival, no hill and no match clock: nothing ticks them, and the rival's soldiers are gone.
        private void StartPharmacy(GameContext context)
        {
            PharmacySettings settings = context.Config.Pharmacy;
            _combat.RetireRivals();
            _zoneView.HideMarker();

            // The marker shares this object, so a hill that is switched off has switched the scenario's home off too.
            gameObject.SetActive(true);
            Pharmacy = gameObject.AddComponent<PharmacyScenario>();
            Pharmacy.Construct(settings, _world, _combat);
            Pharmacy.BeginAt(settings.Start);
            if (settings.Tutorial.IsEnabled)
            {
                Pharmacy.Teach(context.PlayerInput);
            }

            if (context.Config.Playtest.IsRequested)
            {
                gameObject.AddComponent<ScenarioPlaytest>().Construct(context.Config.Playtest, _world, _combat, Pharmacy);
            }

            Decision = Pharmacy.Run;
        }

        // A hill that is switched off in Hill.json has no marker, no reward and no sight bonus.
        private void InstallHill(GameContext context, HillMatch match, HillSettings hillSettings)
        {
            if (!hillSettings.IsEnabled)
            {
                _zoneView.gameObject.SetActive(false);
                return;
            }

            RequireHillOnRoad(hillSettings);
            GiveEveryUnitHillSight(context);
            match.WithHillReward(new HillReward(Hill, _world.Wallet, RivalWallet));
            _zoneView.Construct(Hill);
        }

        // A second copy of the rival's AI can command the player's side; the settings page switches it on and off.
        // While it is on, the match runs at the configured speed and the match log goes to the player log.
        private void InstallAiVsAi(GameContext context, HillMatch match)
        {
            AiVsAiSettings settings = context.Config.AiVsAi;
            var commander = new AiPlayerCommander(_world, _combat, _fortifications)
                .UseTerritory(TerritoryFor(_fortifications.PlayerOwnership));
            RivalBrain playerCommander = commander.Create(context, Hill, RivalClaim);
            PlayerAiProfile = commander.Profile;
            AiVsAi = new AiVsAiSwitch(playerCommander);
            var player = new SideStatus(PlayerSideName, playerCommander, _fortifications.Claim)
                .WithUnits(_combat.LivePlayerUnits).WithWallet(_world.Wallet).WithProfile(PlayerAiProfile);
            var rival = new SideStatus(RivalSideName, Rival, RivalClaim)
                .WithUnits(_combat.LiveEnemyUnits).WithWallet(RivalWallet).WithProfile(RivalProfile);
            MatchChronicle chronicle = new MatchChronicle(Hill, player, rival).WritingTo(Debug.Log).Every(settings.LogIntervalSeconds);
            gameObject.AddComponent<MatchChronicleTicker>().Construct(chronicle, Referee, AiVsAi);
            gameObject.AddComponent<AiVsAiTimeScale>().Construct(AiVsAi, settings.TimeScale);

            match.WithPlayerCommander(AiVsAi);
            AiVsAi.Changed += ShowFogForCommandedSides;
            AiVsAi.Changed += LetCommandedPlayerSearchOnItsOwn;
            if (settings.IsEnabled)
            {
                MatchSquadSizes();
                AiVsAi.TurnOn();
            }
        }

        // While the AI commands both sides the camera is a spectator, so the screen shows what either side sees.
        private void ShowFogForCommandedSides(bool isAiPlayingBothSides)
        {
            if (isAiPlayingBothSides)
            {
                _world.ShownFog.ShowBothSides();
                return;
            }

            _world.ShownFog.ShowPlayerSide();
        }

        // The AI never presses the Search button, so while it plays the player's side that side searches on its own.
        private void LetCommandedPlayerSearchOnItsOwn(bool isAiPlayingBothSides)
        {
            if (isAiPlayingBothSides)
            {
                _fortifications.Capture.SearchWithoutOrders(Team.Blue);
                return;
            }

            _fortifications.Capture.RequireSearchOrders(Team.Blue);
        }

        // Any soldier standing on the hill sees farther, recruits of either side included.
        private void GiveEveryUnitHillSight(GameContext context)
        {
            foreach (CombatUnit unit in _combat.PlayerUnits.Concat(_combat.EnemyUnits))
            {
                AddHillSight(unit);
            }

            context.Recruits.PlayerUnitJoined += unit => AddHillSight(unit.GetComponent<CombatUnit>());
            context.Recruits.EnemyUnitJoined += AddHillSight;
        }

        private void AddHillSight(CombatUnit unit)
        {
            unit.AddBonusSource(new HillSightBonus(Hill, unit.transform));
        }

        // An AI-versus-AI match that starts so gives the rival as many soldiers as the player, at its start point.
        private void MatchSquadSizes()
        {
            Vector3 start = _squad.StartPosition.ToUnity();
            int missing = _combat.LivePlayerUnits.Count(unit => unit.IsAlive) - _combat.LiveEnemyUnits.Count(unit => unit.IsAlive);
            for (int recruit = 0; recruit < missing; recruit++)
            {
                _combat.RecruitEnemyUnit(start);
            }
        }

        // Each house is a target for both sides; a target only counts while the other team owns the house.
        private void LetBothTeamsTargetHouses(HouseLedger ledger)
        {
            ledger.HouseCreated += AddHouseTargets;
            foreach (ClaimedHouse house in ledger.Houses)
            {
                AddHouseTargets(house);
            }
        }

        private void AddHouseTargets(ClaimedHouse house)
        {
            _combat.AddPlayerTarget(new HouseTarget(house, Team.Blue).WithProtection(_fortifications.TerritoryEffects));
            _combat.AddEnemyTarget(new HouseTarget(house, Team.Red).WithProtection(_fortifications.TerritoryEffects));
        }

        // The same starting money as the player, and income from its houses by the player's rates.
        private void FundRival(GameConfig config)
        {
            if (config.Economy.StartingMoney > 0)
            {
                RivalWallet.Deposit(config.Economy.StartingMoney);
            }

            var income = new HouseIncome(RivalClaim, config.HouseIncome, RivalWallet);
            income.Rate.WithModifier(_fortifications.TerritoryEffects);
            gameObject.AddComponent<HouseIncomeTicker>().Construct(income);
        }

        private RivalWorld CreateRivalWorld()
        {
            List<IRivalUnit> units = _enemies.Take(_settings.SquadSize).Select(CreateRivalUnit).ToList();
            System.Numerics.Vector3 start = AverageGroundPosition(units);
            var dropOff = new DropOff(new WorldPoint(start.X, start.Z), RivalWallet);
            _rivalDropOff = new BaseDropOff(RivalClaim, dropOff);
            var scavenging = new ScavengingArea(_world.ScavengingArea.Caches, dropOff, _settings.ScavengeReachMetres);

            CoverGarrisonInstaller garrisons = _fortifications.Garrisons;
            RivalMap map = new RivalMap(Hill, scavenging, garrisons.Cover).WithPlayerEntry(_world.PlayerEntry.ToNumerics());
            var houses = new RivalHouses(_fortifications.Claim, RivalClaim, garrisons.Garrisons.Buildings);
            var sight = new VisibilityGridQuery(_world.RivalVisibilityGrid);
            var intel = new RivalIntel(_combat.LivePlayerUnits, sight, _settings.Decisions.EnemyMemorySeconds)
                .UseOwnership(_fortifications.RivalOwnership)
                .WatchMutants(_combat.LiveMutants);
            _squad = new RivalSquad(units, start);
            RivalSurroundings surroundings = new RivalSurroundings(map, houses, intel).WithTerritory(TerritoryFor(_fortifications.RivalOwnership));
            return new RivalWorld(_squad, surroundings, _settings);
        }

        // Each AI side reads the same territory match, but knows the other side's buildings only as far as it has seen them.
        private RivalTerritory TerritoryFor(OwnershipIntel knowledge)
        {
            return new RivalTerritory(_fortifications.Territory, Referee.Territory, Referee.Clock).WithKnowledge(knowledge);
        }

        // Recruits report at the rival's home, which moves to its base house once it has one.
        private RivalQuartermaster CreateQuartermaster(GameConfig config, RivalWorld world)
        {
            var spawner = new RecruitSpawner(_combat.LiveEnemyUnits, () => world.Home, position => _combat.RecruitEnemyUnit(position).Soldier);
            var outfitter = new RecruitOutfitter(config.Recruit, new SystemRandomSource());
            Barracks barracks = new Barracks(RivalWallet, spawner, outfitter, config.Recruit)
                .WithCostModifier(new TeamRecruitCost(_fortifications.LandmarkPerks, Team.Red));
            gameObject.AddComponent<BarracksTicker>().Construct(barracks);
            FortificationShop shop = new FortificationShop(RivalWallet, config.Fortifications.Definitions).WithPermit(_fortifications.TerritoryEffects);
            var purse = new RivalPurse(RivalWallet, shop, new HouseRepair(config.HouseIncome, RivalWallet));
            return new RivalQuartermaster(purse, barracks).WithTraining(_fortifications.TrainingGrounds);
        }

        // Rival units can garrison like the player's; a garrisoned unit sees through the rival's own fog.
        private IRivalUnit CreateRivalUnit(CombatUnit enemy)
        {
            enemy.GetComponent<NavMeshAgent>().speed = _settings.MoveSpeedMetresPerSecond;
            AutonomousUnit autonomous = enemy.GetComponent<AutonomousUnit>();
            if (autonomous == null || autonomous.Orders == null)
            {
                throw new InvalidOperationException($"{enemy.name} needs a constructed {nameof(AutonomousUnit)}; list {nameof(CombatInstaller)} first.");
            }

            GarrisonOccupant occupant = enemy.GetComponent<GarrisonOccupant>();
            if (occupant == null)
            {
                occupant = enemy.gameObject.AddComponent<GarrisonOccupant>();
            }

            occupant.Construct(new GarrisonOccupantSetup(_fortifications.Garrisons.Bonuses, autonomous.Orders, _world.RivalVisibilityGrid)
                .WithBuildingBonus(_fortifications.Garrisons.BuildingBonus)
                .WithSlotBonusScale(_fortifications.Garrisons.SlotBonusScale)
                .WithRooftopBody(new RooftopBody(enemy.GetComponent<UnitAnimationView>().Body, _world.City.BrokenRoofs))
                .WithWindows(_fortifications.Garrisons.Windows));
            occupant.RestAs(new TeamSoldier(Team.Red, enemy));
            enemy.AddBonusSource(occupant);
            return new RivalUnitAdapter(enemy, autonomous.Orders, occupant);
        }

        private static System.Numerics.Vector3 AverageGroundPosition(IReadOnlyList<IRivalUnit> units)
        {
            float x = units.Average(unit => unit.Position.X);
            float z = units.Average(unit => unit.Position.Z);
            return new System.Numerics.Vector3(x, 0f, z);
        }

        private static System.Numerics.Vector3 CenterOf(HillSettings settings)
        {
            return new System.Numerics.Vector3(settings.CenterXMetres, 0f, settings.CenterZMetres);
        }

        private void RequireHillOnRoad(HillSettings settings)
        {
            if (!_world.CityLayout.IsRoadAt(settings.CenterXMetres, settings.CenterZMetres))
            {
                throw new InvalidOperationException(
                    $"Hill.json puts the hill centre at ({settings.CenterXMetres}, {settings.CenterZMetres}), which is not on a road. Move it onto a street.");
            }
        }

        private void RequireSquadFits(RivalSettings settings)
        {
            if (settings.SquadSize > _enemies.Length)
            {
                throw new InvalidOperationException(
                    $"Hill.json asks for a rival squad of {settings.SquadSize}, but the scene has only {_enemies.Length} enemy units.");
            }
        }

        private void ValidateReferences()
        {
            if (_world == null || _combat == null || _fortifications == null || _zoneView == null || _matchLoop == null || _endPause == null)
            {
                throw new InvalidOperationException($"{nameof(HillRivalInstaller)} on '{name}' needs the world, combat, fortifications and all views assigned.");
            }

            if (_world.CityLayout == null || _combat.LivePlayerUnits == null || _fortifications.Claim == null
                || _fortifications.Garrisons == null || _fortifications.Garrisons.Cover == null)
            {
                throw new InvalidOperationException(
                    $"List {nameof(WorldInstaller)}, {nameof(CombatInstaller)}, {nameof(CoverGarrisonInstaller)} and {nameof(FortificationInstaller)} before {nameof(HillRivalInstaller)}.");
            }

            if (_enemies == null || _enemies.Length == 0 || _enemies.Any(slot => slot == null))
            {
                throw new InvalidOperationException($"{nameof(HillRivalInstaller)} on '{name}' has a missing or empty enemy list.");
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Economy;
using Stilargo.Core.Fog;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hill;
using Stilargo.Core.Income;
using Stilargo.Core.Match;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Rival;
using Stilargo.Core.Scavenging;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fortification;
using Stilargo.Gameplay.Garrison;
using Stilargo.Gameplay.Recruitment;
using Stilargo.Gameplay.Rival;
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
        [SerializeField] private WorldInstaller _world;
        [SerializeField] private CombatInstaller _combat;
        [SerializeField] private FortificationInstaller _fortifications;
        [SerializeField] private CombatUnit[] _enemies;
        [SerializeField] private HillZoneView _zoneView;
        [SerializeField] private HillHudView _hudView;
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

        /// <summary>Null until <see cref="Install"/>. Its current strategy says what the rival is doing.</summary>
        public RivalBrain Rival { get; private set; }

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
            RequireHillOnRoad(hillSettings);
            RequireSquadFits(_settings);

            Hill = new HillControl(new HillZone(CenterOf(hillSettings), hillSettings.RadiusMetres), hillSettings);
            HouseLedger ledger = _fortifications.Ledger;
            LetBothTeamsTargetHouses(ledger);
            Referee = new MatchReferee(Hill, _fortifications.Claim);
            RivalClaim = new HouseClaim(Team.Red, ledger);
            FundRival(context.Config);

            RivalWorld world = CreateRivalWorld();
            Rival = new RivalBrain(world, new RivalStrategySet(), CreateQuartermaster(context.Config, world));
            context.Recruits.EnemyUnitJoined += enemy => _squad.Add(CreateRivalUnit(enemy));
            Rival.Start();

            _matchLoop.Construct(new HillMatch(Hill, Rival, Referee), _combat.LivePlayerUnits, _combat.LiveEnemyUnits);
            _zoneView.Construct(Hill);
            _hudView.Construct(Hill, Rival, Referee);
            _endPause.Construct(Referee);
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
            _combat.AddPlayerTarget(new HouseTarget(house, Team.Blue));
            _combat.AddEnemyTarget(new HouseTarget(house, Team.Red));
        }

        // The same starting money as the player, and income from its houses by the player's rates.
        private void FundRival(GameConfig config)
        {
            if (config.Economy.StartingMoney > 0)
            {
                RivalWallet.Deposit(config.Economy.StartingMoney);
            }

            var income = new HouseIncome(RivalClaim, config.HouseIncome, RivalWallet);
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
            var intel = new RivalIntel(_combat.LivePlayerUnits, sight, _settings.Decisions.EnemyMemorySeconds);
            _squad = new RivalSquad(units, start);
            return new RivalWorld(_squad, new RivalSurroundings(map, houses, intel), _settings);
        }

        // Recruits report at the rival's home, which moves to its base house once it has one.
        private RivalQuartermaster CreateQuartermaster(GameConfig config, RivalWorld world)
        {
            var spawner = new RecruitSpawner(_combat.LiveEnemyUnits, () => world.Home, position => _combat.RecruitEnemyUnit(position));
            var barracks = new Barracks(RivalWallet, config.Recruit, spawner);
            gameObject.AddComponent<BarracksTicker>().Construct(barracks);
            var shop = new FortificationShop(RivalWallet, config.Fortifications.Definitions);
            var purse = new RivalPurse(RivalWallet, shop, new HouseRepair(config.HouseIncome, RivalWallet));
            return new RivalQuartermaster(purse, barracks);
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

            occupant.Construct(new GarrisonOccupantSetup(_fortifications.Garrisons.Bonuses, autonomous.Orders, _world.RivalVisibilityGrid));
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
            if (_world == null || _combat == null || _fortifications == null || _zoneView == null
                || _hudView == null || _matchLoop == null || _endPause == null)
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

using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hill;
using Stilargo.Core.Income;
using Stilargo.Core.Rival;
using Stilargo.Core.Scavenging;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fortification;
using Stilargo.Gameplay.Garrison;
using Stilargo.Gameplay.Rival;
using Stilargo.Gameplay.Scavenging;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;

namespace Stilargo.Gameplay.Hill
{
    /// <summary>
    /// Builds the AI that commands the player's (Blue) side in AI-versus-AI mode. It is the rival's brain with the
    /// sides swapped: it sees through the player's fog, spends the player's wallet, trains in the player's barracks
    /// and treats the rival's houses as the ones to raid.
    /// </summary>
    public sealed class AiPlayerCommander
    {
        private readonly WorldInstaller _world;
        private readonly CombatInstaller _combat;
        private readonly FortificationInstaller _fortifications;

        private RivalSquad _squad;
        private RivalTerritory _territory;

        public AiPlayerCommander(WorldInstaller world, CombatInstaller combat, FortificationInstaller fortifications)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _fortifications = fortifications ?? throw new ArgumentNullException(nameof(fortifications));
        }

        /// <summary>The style and difficulty the AI plays the player's side with; null until <see cref="Create"/>.</summary>
        public AiCommanderProfile Profile { get; private set; }

        /// <summary>Lets this commander value buildings and play the timer; call before <see cref="Create"/>.</summary>
        public AiPlayerCommander UseTerritory(RivalTerritory territory)
        {
            _territory = territory ?? throw new ArgumentNullException(nameof(territory));
            return this;
        }

        /// <param name="rivalHouses">The rival's (Red) houses, which this commander raids.</param>
        public RivalBrain Create(GameContext context, HillControl hill, HouseClaim rivalHouses)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            RivalSettings settings = context.Config.Rival;
            RivalWorld world = CreateWorld(settings, hill, rivalHouses);
            Profile = new AiCommanderProfile(world, context.Config.AiProfiles, context.Config.AiProfiles.PlayerStart);
            context.Recruits.PlayerUnitJoined += unit => _squad.Add(CreateUnit(unit));
            FortificationShop shop = new FortificationShop(_world.Wallet, context.Config.Fortifications.Definitions)
                .WithPermit(_fortifications.TerritoryEffects);
            var purse = new RivalPurse(_world.Wallet, shop, new HouseRepair(context.Config.HouseIncome, _world.Wallet));
            return new RivalBrain(world, new RivalStrategySet(), new RivalQuartermaster(purse, _fortifications.PlayerBarracks).WithTraining(_fortifications.TrainingGrounds));
        }

        private RivalWorld CreateWorld(RivalSettings settings, HillControl hill, HouseClaim rivalHouses)
        {
            List<IRivalUnit> units = _combat.PlayerUnits.Select(unit => CreateUnit(unit.GetComponent<SelectableUnit>())).ToList();
            System.Numerics.Vector3 start = WorldVectorConversion.ToNumerics(_world.PlayerEntry);

            // The player's own scavenging area: its drop-off already follows the player's base.
            ScavengingArea scavenging = _world.ScavengingArea;

            CoverGarrisonInstaller garrisons = _fortifications.Garrisons;
            RivalMap map = new RivalMap(hill, scavenging, garrisons.Cover)
                .WithPlayerEntry(WorldVectorConversion.ToNumerics(_world.RivalEntry));
            var houses = new RivalHouses(rivalHouses, _fortifications.Claim, garrisons.Garrisons.Buildings);
            var sight = new VisibilityGridQuery(_world.VisibilityGrid);
            var intel = new RivalIntel(_combat.LiveEnemyUnits, sight, settings.Decisions.EnemyMemorySeconds)
                .UseOwnership(_fortifications.PlayerOwnership)
                .WatchMutants(_combat.LiveMutants);
            _squad = new RivalSquad(units, start);
            var surroundings = new RivalSurroundings(map, houses, intel);
            if (_territory != null)
            {
                surroundings.WithTerritory(_territory);
            }

            return new RivalWorld(_squad, surroundings, settings);
        }

        // The garrison occupant was set up by the cover and garrison installer, with the player's fog.
        private static IRivalUnit CreateUnit(SelectableUnit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            CombatUnit combatUnit = unit.GetComponent<CombatUnit>();
            GarrisonOccupant occupant = unit.GetComponent<GarrisonOccupant>();
            if (combatUnit == null || occupant == null || unit.Orders == null)
            {
                throw new InvalidOperationException(
                    $"{unit.name} needs a constructed {nameof(CombatUnit)} and {nameof(GarrisonOccupant)}; list {nameof(CoverGarrisonInstaller)} before {nameof(HillRivalInstaller)}.");
            }

            var adapter = new RivalUnitAdapter(combatUnit, unit.Orders, occupant);
            ScavengerComponent scavenger = unit.GetComponent<ScavengerComponent>();
            return scavenger == null ? adapter : adapter.WithCarrier(scavenger.Carrier);
        }
    }
}

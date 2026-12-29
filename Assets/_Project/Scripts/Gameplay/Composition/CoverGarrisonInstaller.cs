using System;
using System.Collections.Generic;
using Stilargo.Core.Cover;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Cover;
using Stilargo.Gameplay.Garrison;
using Stilargo.Gameplay.GarrisonViews;
using Stilargo.Gameplay.Orders;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Derives cover points and garrison slots from the city and hands them to the units:
    /// every unit gets cover, player units can garrison buildings by right-clicking them.
    /// List it after <see cref="WorldInstaller"/> (city, fog) and <see cref="CombatInstaller"/> (units, orders).
    /// </summary>
    public sealed class CoverGarrisonInstaller : Installer
    {
        [SerializeField] private WorldInstaller _world;
        [SerializeField] private MoveOrderController _moveOrderController;
        [SerializeField] private SelectableUnit[] _units;
        [SerializeField] private CombatUnit[] _enemies;
        [SerializeField] private CoverPointView _coverPointView;
        [SerializeField] private GarrisonSlotMarkerView _slotMarkerView;

        private GarrisonExitOnMove _exitOnMove;
        private GarrisonOccupantRegistry _registry;
        private CoverChoice _coverChoice;
        private readonly CoverClaims _coverClaims = new CoverClaims();

        /// <summary>The enterable buildings; null until <see cref="Install"/> has run.</summary>
        public GarrisonDirectory Garrisons { get; private set; }

        /// <summary>Every cover point along the streets; null until <see cref="Install"/> has run.</summary>
        public CoverMap Cover { get; private set; }

        /// <summary>What the building adds for its garrison (the block bonus); passes on nothing until territory is set up.</summary>
        public BuildingBonusLink BuildingBonus { get; } = new BuildingBonusLink();

        /// <summary>How much of the slot bonus a building lets its garrison keep (less while training); full until training is set up.</summary>
        public SlotBonusScaleLink SlotBonusScale { get; } = new SlotBonusScaleLink();

        /// <summary>What a garrison slot gives its occupant; the same for both sides.</summary>
        public GarrisonBonuses Bonuses { get; } = new GarrisonBonuses();

        /// <summary>Window fire arcs and switching for both sides; null until <see cref="Install"/> has run.</summary>
        public GarrisonCombatSettings Windows { get; private set; }

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ValidateReferences();
            _coverChoice = new CoverChoice(context.Config.Suppression);
            Windows = context.Config.Garrison;
            InstallCover();
            InstallGarrisons();
            context.Recruits.PlayerUnitJoined += SetUpRecruit;
            context.Recruits.EnemyUnitJoined += AddCover;
        }

        private void OnDestroy()
        {
            if (_exitOnMove != null)
            {
                _exitOnMove.Dispose();
            }
        }

        private void InstallCover()
        {
            CoverSettings settings = CoverSettings.Default;
            IReadOnlyList<CoverPoint> points = new CoverPointGenerator(settings).Generate(_world.CityLayout, _world.City.QuaySteps);
            Cover = new CoverMap(points, settings);
            _coverPointView.Construct(points, _world.City.Props);

            foreach (SelectableUnit unit in _units)
            {
                AddCover(unit.GetComponent<CombatUnit>());
            }

            foreach (CombatUnit enemy in _enemies)
            {
                AddCover(enemy);
            }
        }

        // Every unit, either side, gets the cover bonus and runs for cover on its own when pinned down while idle.
        private void AddCover(CombatUnit unit)
        {
            unit.AddBonusSource(new CoverBonusSource(Cover, unit.transform));
            unit.gameObject.AddComponent<CoverSeeker>().Construct(Cover, _coverChoice, _coverClaims);
        }

        private void SetUpRecruit(SelectableUnit unit)
        {
            AddCover(unit.GetComponent<CombatUnit>());
            AddOccupant(unit, PlayerOccupantSetup(unit), _registry);
        }

        private void InstallGarrisons()
        {
            IReadOnlyList<GarrisonBuilding> buildings = new GarrisonSlotGenerator(new GarrisonLayoutSettings()).Generate(_world.CityLayout);
            var directory = new GarrisonDirectory(buildings, _world.CityLayout.CellSize);
            Garrisons = directory;
            _registry = new GarrisonOccupantRegistry();

            foreach (SelectableUnit unit in _units)
            {
                AddOccupant(unit, PlayerOccupantSetup(unit), _registry);
            }

            _moveOrderController.AddHandler(new GarrisonCommandHandler(directory, _registry));
            _exitOnMove = new GarrisonExitOnMove(_moveOrderController, _registry);
            _slotMarkerView.Construct(buildings);
        }

        private GarrisonOccupantSetup PlayerOccupantSetup(SelectableUnit unit)
        {
            return new GarrisonOccupantSetup(Bonuses, unit.Orders, _world.VisibilityGrid)
                .WithBuildingBonus(BuildingBonus)
                .WithSlotBonusScale(SlotBonusScale)
                .WithRooftopBody(new RooftopBody(unit.GetComponent<UnitAnimationView>().Body, _world.City.BrokenRoofs))
                .WithWindows(Windows);
        }

        private static void AddOccupant(SelectableUnit unit, GarrisonOccupantSetup setup, GarrisonOccupantRegistry registry)
        {
            GarrisonOccupant occupant = unit.GetComponent<GarrisonOccupant>();
            CombatUnit combatUnit = unit.GetComponent<CombatUnit>();
            if (occupant == null || combatUnit == null)
            {
                throw new InvalidOperationException($"{unit.name} needs a {nameof(GarrisonOccupant)} and a {nameof(CombatUnit)}.");
            }

            occupant.Construct(setup);
            occupant.RestAs(new TeamSoldier(Team.Blue, combatUnit));
            registry.Add(unit, occupant);
            combatUnit.AddBonusSource(occupant);
            combatUnit.Died += () => registry.Remove(unit);
        }

        private void ValidateReferences()
        {
            if (_world == null || _moveOrderController == null || _coverPointView == null || _slotMarkerView == null)
            {
                throw new InvalidOperationException($"{nameof(CoverGarrisonInstaller)} on '{name}' needs a world, move orders and both views assigned.");
            }

            if (_world.CityLayout == null)
            {
                throw new InvalidOperationException($"{nameof(WorldInstaller)} has not installed yet; list it before {nameof(CoverGarrisonInstaller)}.");
            }

            RequireNoEmptySlots(_units, "unit");
            RequireNoEmptySlots(_enemies, "enemy");
        }

        private void RequireNoEmptySlots(UnityEngine.Object[] slots, string slotName)
        {
            if (slots == null)
            {
                throw new InvalidOperationException($"{nameof(CoverGarrisonInstaller)} on '{name}' has no {slotName} list.");
            }

            for (int index = 0; index < slots.Length; index++)
            {
                if (slots[index] == null)
                {
                    throw new InvalidOperationException($"{nameof(CoverGarrisonInstaller)} on '{name}' has an empty {slotName} slot at index {index}.");
                }
            }
        }
    }
}

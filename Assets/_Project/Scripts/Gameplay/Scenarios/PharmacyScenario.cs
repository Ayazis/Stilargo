using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Core.Input;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Scenarios.Tutorial;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;

namespace Stilargo.Gameplay.Scenarios
{
    /// <summary>
    /// Runs the Pharmacy scenario in the world: lays the companion down upstairs, watches where the soldiers are and what
    /// they found, and sends the mutants when the medicine comes home. The rules are <see cref="PharmacyRun"/>'s.
    /// </summary>
    public sealed class PharmacyScenario : MonoBehaviour
    {
        private const float FoundWithinMetres = 3f;
        private const int CompanionFloor = 1;
        private const float WayOutMetres = 30f;

        private PharmacySettings _settings;
        private WorldInstaller _world;
        private CombatInstaller _combat;
        private CombatUnit _companion;
        private SiegeAttackers _attackers;
        private ScavengerMeeting _meeting;
        private TutorialWatch _watch;
        private PharmacyTutorial _tutorial;

        public PharmacyRun Run { get; private set; }

        public PharmacyReport Report { get; private set; }

        public ScavengerTalk ScavengerTalk { get; private set; }

        public Vector3 CompanionPoint => _companion.transform.position;

        public Vector3 ScavengerPoint { get; private set; }

        /// <summary>Counted from 1.</summary>
        public int StoreroomNumber => _settings.Storeroom.RoomNumber;

        public int AttackersStanding => _attackers.StandingCount;

        public void Construct(PharmacySettings settings, WorldInstaller world, CombatInstaller combat)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _world = world != null ? world : throw new ArgumentNullException(nameof(world));
            _combat = combat != null ? combat : throw new ArgumentNullException(nameof(combat));
            Run = new PharmacyRun(settings);
            Report = new PharmacyReport(Run);
            _attackers = new SiegeAttackers(combat.Mutants, world.StartHouse, settings.Siege.SpawnDistanceMetres);
            Run.Siege.WaveSent += _attackers.Send;
            Run.Siege.Ended += _attackers.GiveUp;
            Run.MilestoneReached += OnMilestone;
            combat.HouseSearch.ItemsFound += OnItemsFound;
            LayCompanionDown();
            PlaceScavenger();
            PostPatrols();
        }

        private void PostPatrols()
        {
            Vector3 home = _world.StartHouse.Frame.Centre;
            Vector3 pharmacy = _world.Pharmacy.Frame.Centre;
            var way = new WayPlan(_settings.Way, new System.Numerics.Vector2(home.x, home.z), new System.Numerics.Vector2(pharmacy.x, pharmacy.z));
            foreach ((System.Numerics.Vector2 from, System.Numerics.Vector2 to) in way.Patrols())
            {
                _combat.Mutants.PostPatrol(new Vector3(from.X, 0f, from.Y), new Vector3(to.X, 0f, to.Y));
            }
        }

        /// <summary>Explains the game along the way, by what the player does.</summary>
        public void Teach(IPlayerInput input)
        {
            _watch = new TutorialWatch(_combat, _world, input, _meeting);
            _tutorial = new PharmacyTutorial(_watch, _settings.Tutorial);
            Report.WithTutorial(_tutorial);
        }

        private void PlaceScavenger()
        {
            StartHouse pharmacy = _world.Pharmacy;
            FloorLayout ground = pharmacy.Layout.Ground;
            GridPosition spot = ground.FreeCells(ground.Rooms[_settings.Scavenger.RoomNumber - 1]).First();
            _meeting = new ScavengerMeeting(_settings.Scavenger);
            ScavengerTalk = new ScavengerTalk(_meeting);
            Vector3 wayOut = _combat.Mutants.GroundNear(pharmacy.Frame.Centre + (Vector3.back * WayOutMetres));
            ScavengerPoint = pharmacy.Frame.CellCentre(spot, 0);
            gameObject.AddComponent<RivalScavenger>().Construct(_meeting, _settings.Scavenger, _combat, (ScavengerPoint, wayOut));
        }

        private void Update()
        {
            if (Run == null || Run.IsDecided)
            {
                return;
            }

            int standing = 0;
            foreach (ICombatTarget target in _combat.LivePlayerUnits)
            {
                if (target is CombatUnit soldier && soldier.IsAlive)
                {
                    standing++;
                    Watch(soldier);
                }
            }

            Run.Tick(Time.deltaTime, standing, _attackers.StandingCount);
            if (_tutorial != null)
            {
                _watch.Look();
                _tutorial.Tick(Run.Goal, Time.deltaTime);
            }
        }

        private void Watch(CombatUnit soldier)
        {
            Run.Notice(soldier.Combat.Gear, soldier.Vitals);
            Vector3 position = soldier.transform.position;
            if (_companion.IsDown && Vector3.Distance(position, _companion.transform.position) <= FoundWithinMetres && _combat.IsInSight(_companion.Position))
            {
                Run.Reach(PharmacyMilestone.CompanionFound);
            }

            if (_world.Pharmacy != null && _world.Pharmacy.Frame.Contains(position))
            {
                Run.Reach(PharmacyMilestone.PharmacyReached);
            }

            if (Run.HasReached(PharmacyMilestone.MedicineTaken) && _world.StartHouse.Frame.Contains(position))
            {
                Run.Reach(PharmacyMilestone.HomeReached);
            }
        }

        private void LayCompanionDown()
        {
            StartHouse house = _world.StartHouse;
            FloorLayout floor = house.Layout.Floors[CompanionFloor];
            if (_settings.CompanionRoomNumber > floor.Rooms.Count)
            {
                throw new InvalidOperationException($"Pharmacy.json puts the companion in room {_settings.CompanionRoomNumber}, but the first floor has {floor.Rooms.Count} rooms.");
            }

            LayoutRoom room = floor.Rooms[_settings.CompanionRoomNumber - 1];
            (GridPosition feet, GridPosition head) = CasualtyPlacement.In(floor, room, house.Props, house.Settings).Find();
            _companion = _combat.AddCasualty(house.Frame.CellCentre(feet, CompanionFloor), house.Frame.CellCentre(head, CompanionFloor));
            var interaction = new CompanionInteraction(Run, _combat.SelectionController.Selection, _combat.CombatByUnit, _companion.Position, _combat.IsInSight);
            _combat.HouseInteractions.Add(InteractionSpot.OnModel(interaction, _companion.gameObject));
        }

        private void OnItemsFound(IReadOnlyList<FoundItem> items)
        {
            if (items.Any(item => item.Kind == FoundKind.Medicine))
            {
                Run.Reach(PharmacyMilestone.MedicineTaken);
                _meeting.MedicineTaken();
                _combat.Sounds.Make(_world.Pharmacy.Frame.Centre.ToNumerics(), _settings.Storeroom.MedicineNoiseMetres);
            }
        }

        private void OnMilestone(PharmacyMilestone milestone)
        {
            if (milestone == PharmacyMilestone.CompanionTreated)
            {
                _combat.WakeCasualty(_companion);
            }
        }
    }
}

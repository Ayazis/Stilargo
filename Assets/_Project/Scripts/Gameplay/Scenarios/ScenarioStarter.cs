using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Scenarios;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Scenarios
{
    /// <summary>Puts the soldiers where a <see cref="ScenarioStart"/> says, with what they would carry by then.</summary>
    internal sealed class ScenarioStarter
    {
        private const float FromLandingMetres = 4f;
        private const float FromWindowMetres = 3f;
        private const float ApartMetres = 1.3f;
        private const int PlanksForTheSiege = 2;

        // Beside the first soldier, in the order they are tried.
        private static readonly Vector3[] Beside = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

        private readonly WorldInstaller _world;
        private readonly CombatInstaller _combat;
        private readonly Vector3 _companion;

        public ScenarioStarter(WorldInstaller world, CombatInstaller combat, Vector3 companion)
        {
            _world = world != null ? world : throw new ArgumentNullException(nameof(world));
            _combat = combat != null ? combat : throw new ArgumentNullException(nameof(combat));
            _companion = companion;
        }

        public void Begin(ScenarioStart start)
        {
            CombatUnit first = _combat.LivePlayerUnits.OfType<CombatUnit>().First(unit => unit.IsAlive);
            Vector3 middle = _combat.Mutants.GroundNear(PlaceOf(start.Place, first));
            if (!first.GetComponent<NavMeshAgent>().Warp(middle))
            {
                throw new InvalidOperationException($"Could not put {first.name} at {middle} for the start at {start.Place}.");
            }

            var squad = new List<CombatUnit> { first };
            foreach (Vector3 spot in SpotsBeside(middle).Take(start.Soldiers - 1))
            {
                CombatUnit other = _combat.AddBystander(spot);
                _combat.WelcomeBystander(other);
                squad.Add(other);
            }

            foreach (CombatUnit soldier in squad)
            {
                Equip(soldier, start);
            }

            _combat.SelectionController.Selection.Replace(squad.Select(soldier => soldier.GetComponent<SelectableUnit>()));
            _combat.CameraRig.FocusOn(middle);
            Debug.Log($"[Start] {squad.Count} at {start.Place}: {string.Join(", ", squad.Select(soldier => soldier.transform.position))}.");
        }

        private Vector3 PlaceOf(StartPlace place, CombatUnit first)
        {
            CanalFerry boat = _world.City.Ferry;
            CanalBank homeBank = boat.BankOf(_companion.ToNumerics());
            CanalBank farBank = homeBank == CanalBank.North ? CanalBank.South : CanalBank.North;
            switch (place)
            {
                case StartPlace.Boat:
                    return AtLanding(boat, homeBank);
                case StartPlace.Pharmacy:
                    Vector3 landing = boat.Landing(farBank).ToUnity();
                    HouseWindow window = _combat.Windows.Of(_world.Pharmacy.Layout).OrderBy(candidate => Vector3.Distance(candidate.Spot.Centre.ToUnity(), landing)).First();
                    return (window.Spot.Centre + (window.Spot.Across * FromWindowMetres)).ToUnity();
                case StartPlace.Storeroom:
                    return _combat.HouseSearch.Rooms.SelectMany(room => room.Containers).First(item => item.Supplies.Medicine).Approach.ToUnity();
                case StartPlace.WayBack:
                    return AtLanding(boat, farBank);
                case StartPlace.Home:
                    return _companion;
                default:
                    return first.transform.position;
            }
        }

        private static Vector3 AtLanding(CanalFerry boat, CanalBank bank)
        {
            Vector3 landing = boat.Landing(bank).ToUnity();
            return landing + ((bank == CanalBank.North ? Vector3.forward : Vector3.back) * FromLandingMetres);
        }

        // Not through a wall, into the next room.
        private static IEnumerable<Vector3> SpotsBeside(Vector3 middle)
        {
            var free = Beside.Select(side => middle + (side * ApartMetres)).Where(spot => !NavMesh.Raycast(middle, spot, out _, NavMesh.AllAreas)).ToList();
            return free.Concat(Enumerable.Repeat(middle, Beside.Length));
        }

        private static void Equip(CombatUnit soldier, ScenarioStart start)
        {
            SurvivorGear gear = soldier.Combat.Gear;
            foreach (PharmacyMilestone done in start.Done)
            {
                switch (done)
                {
                    case PharmacyMilestone.LightFound:
                        gear.TakeFlashlight();
                        gear.SwitchLight(false);
                        break;
                    case PharmacyMilestone.BandageFound:
                        gear.TryPack(PackItem.Bandage);
                        break;
                    case PharmacyMilestone.WoundTreated:
                        soldier.Vitals.Treat(soldier.Vitals.Max);
                        break;
                    case PharmacyMilestone.KnifeFound:
                        gear.TakeKnife();
                        break;
                }
            }

            for (int plank = 0; start.Place == StartPlace.Home && plank < PlanksForTheSiege; plank++)
            {
                gear.TryPack(PackItem.Plank);
            }
        }
    }
}

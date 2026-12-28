using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Orders;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Mutants;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Wires the scenario's windows: which ones of the walkable houses can be climbed through, mutants that look for a way
    /// in, and soldiers that climb, peek and board windows up.
    /// </summary>
    public sealed class WindowDefence
    {
        private readonly WorldInstaller _world;
        private readonly WindowSettings _settings;
        private readonly DoorSettings _doorSettings;
        private readonly WaysIn _waysIn;
        private readonly EvenShare _climbers;
        private readonly Dictionary<HouseWindow, (StartHouse House, WindowBoards Boards, WindowCrossing Crossing)> _places = new Dictionary<HouseWindow, (StartHouse, WindowBoards, WindowCrossing)>();

        /// <param name="world">Has its houses, their doors and the NavMesh ready.</param>
        public WindowDefence(WorldInstaller world, GameConfig config)
        {
            _world = world != null ? world : throw new ArgumentNullException(nameof(world));
            _settings = config.Pharmacy.Windows;
            _doorSettings = config.Doors;
            _climbers = new EvenShare(_settings.ClimberShare);
            _waysIn = new WaysIn(world.Doors, Windows, point => world.Houses.At(point.ToUnity())?.Layout);
            var boards = new WindowBoardsBuilder(config.StartHouseLook, world.City.Doors);
            foreach (StartHouse house in world.Houses.All)
            {
                OpenWindows(house, boards, config.StartHouseLook.WindowSillMetres);
            }

            if (world.Pharmacy != null)
            {
                BoardUpRoom(world.Pharmacy, config.Pharmacy.Storeroom.RoomNumber);
            }
        }

        public HouseWindows Windows { get; } = new HouseWindows();

        /// <summary>
        /// Lets a mutant look for a way into the house its prey is in. A fixed share climbs through windows; to the
        /// others windows are walls, so they keep to the doors.
        /// </summary>
        public void LetBreakIn(CombatUnit mutant)
        {
            NavMeshAgent agent = mutant.GetComponent<NavMeshAgent>();
            agent.areaMask &= ~WindowCrossing.SoldierAreaMask;
            bool isClimber = _climbers.TakesNext();
            if (!isClimber)
            {
                agent.areaMask &= ~WindowCrossing.MutantAreaMask;
            }

            Func<InteriorLayout, IEnumerable<IWayIn>> waysInto = isClimber ? _waysIn.DoorsAndWindowsInto : (Func<InteriorLayout, IEnumerable<IWayIn>>)_waysIn.DoorsInto;
            BreakIn breakIn = new BreakIn(_waysIn, waysInto, _settings).Walking(_world.Doors, new NavMeshWalkDistance(agent.areaMask).Between);
            mutant.GetComponent<DoorBreaker>().BreakInWith(breakIn, new WindowBasher(_doorSettings, breakIn));
        }

        /// <summary>Lets soldiers with free hands climb through the windows.</summary>
        public WindowClimbing LetClimb(DoorActions actions)
        {
            return new WindowClimbing(actions, _settings, window => _places[window].Crossing);
        }

        /// <summary>Lets a soldier sent into or out of a house climb through a window when that is the shorter way.</summary>
        public IWayOpener WaysFor(ISelectable unit, DoorsOnTheWay doors, WindowClimbing climbing)
        {
            return new WindowsOnTheWay(unit, doors, climbing, (Windows, _waysIn.HouseAt));
        }

        /// <summary>Makes every window something to point at.</summary>
        /// <param name="isInSight">Whether the player sees a point now.</param>
        public void ShowOn(HouseInteractions interactions, WindowMenu menu, HousePeekPlaces peeks, (UnitSelection Selection, Func<System.Numerics.Vector3, bool> IsInSight) player)
        {
            foreach (KeyValuePair<HouseWindow, (StartHouse House, WindowBoards Boards, WindowCrossing Crossing)> place in _places)
            {
                var interaction = new WindowInteraction(
                    menu, peeks.At(place.Key), place.Key, window => IsNear(player.Selection, window) && IsShown(window, player.IsInSight));
                place.Value.House.Parts.TryGetWindow(place.Key.Opening, out GameObject model);
                interactions.Add(InteractionSpot.OnPart(interaction, place.Value.Boards.Pane, model));
            }
        }

        private void OpenWindows(StartHouse house, WindowBoardsBuilder boards, float sillMetres)
        {
            foreach (WallPiece opening in ClimbableWindows.In(house.Layout.Ground))
            {
                DoorSpot spot = house.Frame.SpotOf(opening, house.Layout.Ground.Index);
                if (!WindowLandings.TryFind(spot, out (Vector3 Outside, Vector3 Inside) landings))
                {
                    continue;
                }

                var window = new HouseWindow(opening, spot, _settings, _doorSettings);
                Windows.Add(house.Layout, window);
                var crossing = new GameObject("Window crossing");
                crossing.transform.SetParent(house.Parts.Root, false);
                WindowCrossing way = crossing.AddComponent<WindowCrossing>();
                way.LeadInto(house);
                way.Construct(window, landings, (sillMetres, _settings.ClimbSeconds), _world.City.WalkerType);
                _places.Add(window, (house, boards.Build(window, house), way));
            }

            Debug.Log($"[Windows] {Windows.Of(house.Layout).Count} ground-floor windows of {house.Parts.Root.name} can be climbed through.");
        }

        // Whoever locked the medicine away also boarded up the windows, or a climb would make the key pointless.
        private void BoardUpRoom(StartHouse house, int roomNumber)
        {
            LayoutRoom room = house.Layout.Ground.Rooms[roomNumber - 1];
            foreach (HouseWindow window in Windows.Of(house.Layout))
            {
                if (window.Opening.Line.Borders(room.Area))
                {
                    window.Barricade();
                }
            }
        }

        private bool IsNear(UnitSelection selection, HouseWindow window)
        {
            return selection.Selected.Any(unit => window.Spot.GroundDistanceTo(unit.Position) <= _doorSettings.MarkerRangeMetres);
        }

        private bool IsShown(HouseWindow window, Func<System.Numerics.Vector3, bool> isInSight)
        {
            return Math.Max(0, _places[window].House.ViewedFloor) == window.Floor && window.Spot.IsSeen(isInSight);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Everything soldiers can peek past at the walkable houses: their doors, windows and outside corners.</summary>
    public sealed class HousePeekPlaces
    {
        private const float CornerBoxWidthMetres = 0.6f;
        private const float CornerBoxHeightMetres = 2f;
        private const float Half = 0.5f;

        private readonly Dictionary<IPeekPlace, StartHouse> _houseOf = new Dictionary<IPeekPlace, StartHouse>();
        private readonly Dictionary<HouseWindow, WindowPeek> _byWindow = new Dictionary<HouseWindow, WindowPeek>();

        /// <param name="windows">The windows that can be used; null when windows are only looks.</param>
        public HousePeekPlaces(WalkableHouses houses, HouseDoors doors, HouseWindows windows)
        {
            foreach (StartHouse house in houses.All)
            {
                foreach (Door door in doors.Of(house.Layout))
                {
                    Places.AddDoor(door, door.Doorway.Line.Length * house.Frame.CellMetres);
                }

                foreach (HouseWindow window in windows?.Of(house.Layout) ?? Array.Empty<HouseWindow>())
                {
                    _byWindow.Add(window, new WindowPeek(window));
                    Places.Add(_byWindow[window]);
                }

                AddCorners(house);
                foreach (IPeekPlace place in Places.All.Where(place => !_houseOf.ContainsKey(place)).ToList())
                {
                    _houseOf.Add(place, house);
                }
            }
        }

        public PeekPlaces Places { get; } = new PeekPlaces();

        public WindowPeek At(HouseWindow window)
        {
            return _byWindow[window];
        }

        /// <summary>Whether a place is on the floor in view of its house, or on the ground floor of one shown whole.</summary>
        public bool IsOnViewedFloor(IPeekPlace place)
        {
            return place.Floor == Math.Max(0, _houseOf[place].ViewedFloor);
        }

        public IEnumerable<InteractionSpot> CornerSpots(PeekMenu menu)
        {
            var size = new Vector3(CornerBoxWidthMetres, CornerBoxHeightMetres, CornerBoxWidthMetres);
            return Places.All.OfType<CornerPeek>().Select(corner => InteractionSpot.InBox(
                new CornerInteraction(menu, corner),
                new Bounds(corner.Centre.ToUnity() + (Vector3.up * (CornerBoxHeightMetres * Half)), size)));
        }

        private void AddCorners(StartHouse house)
        {
            GridRect footprint = house.Layout.Ground.Footprint;
            foreach ((int x, Facing side) in new[] { (footprint.Min.X, Facing.West), (footprint.XMax, Facing.East) })
            {
                foreach ((int y, Facing end) in new[] { (footprint.Min.Y, Facing.South), (footprint.YMax, Facing.North) })
                {
                    Vector3 corner = house.Frame.Corner(new GridPosition(x, y), 0);
                    Places.Add(new CornerPeek(
                        corner.ToNumerics(),
                        StartHouseFrame.DirectionOf(side).ToNumerics(),
                        StartHouseFrame.DirectionOf(end).ToNumerics()));
                }
            }
        }
    }
}

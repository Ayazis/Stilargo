using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The rooms of every walkable house, as the search and the HUD know them.</summary>
    public sealed class HouseRooms
    {
        private readonly WalkableHouses _houses;
        private readonly Dictionary<StartHouse, WalkableInterior> _interiors;

        public HouseRooms(WalkableHouses houses, FloorNames names)
        {
            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
            _interiors = houses.All.ToDictionary(house => house, house => new WalkableInterior(house.Layout, names));
        }

        public WalkableInterior InteriorOf(StartHouse house)
        {
            return _interiors[house];
        }

        /// <summary>The room a world point is in; null outdoors and on the stairs.</summary>
        public InteriorRoom RoomAt(Vector3 point)
        {
            StartHouse house = _houses.At(point);
            return house == null ? null : _interiors[house].RoomAt(house.Frame.FloorOf(point), house.Frame.CellOf(point));
        }

        /// <summary>Where a layout cell on a floor of the house is in the world.</summary>
        public static Func<GridPosition, int, System.Numerics.Vector3> PointsIn(StartHouse house)
        {
            return (cell, level) => house.Frame.CellCentre(cell, level).ToNumerics();
        }

        /// <summary>Where the containers of the house stand.</summary>
        public static ContainerPlacement ContainersIn(StartHouse house)
        {
            return new ContainerPlacement(house.Settings, PointsIn(house));
        }
    }
}

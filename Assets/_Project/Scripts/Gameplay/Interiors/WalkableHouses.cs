using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.Doors;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The houses soldiers can walk into, the start house first, and which of them a point or a door is in.</summary>
    public sealed class WalkableHouses
    {
        private readonly List<StartHouse> _houses;

        public WalkableHouses(IEnumerable<StartHouse> houses)
        {
            _houses = (houses ?? throw new ArgumentNullException(nameof(houses))).Where(house => house != null).ToList();
            foreach (StartHouse house in _houses)
            {
                house.ViewedFloorChanged += () => ViewedFloorChanged?.Invoke();
            }
        }

        /// <summary>The cutaway of one of the houses shows another floor.</summary>
        public event Action ViewedFloorChanged;

        public IReadOnlyList<StartHouse> All => _houses;

        /// <summary>The house a world point is inside, at any height; null outdoors.</summary>
        public StartHouse At(Vector3 point)
        {
            foreach (StartHouse house in _houses)
            {
                if (house.Frame.Contains(point))
                {
                    return house;
                }
            }

            return null;
        }

        /// <summary>The floor a point is on in its house; the ground floor outdoors.</summary>
        public int FloorOf(Vector3 point)
        {
            StartHouse house = At(point);
            return house == null ? 0 : house.Frame.FloorOf(point);
        }

        /// <summary>The floor in view in the house at a point; the ground floor outdoors and in a house shown whole.</summary>
        public int ViewedFloorAt(Vector3 point)
        {
            StartHouse house = At(point);
            return house == null ? 0 : Math.Max(0, house.ViewedFloor);
        }

        /// <summary>The highest floor in view in any of the houses; the ground floor when all are shown whole.</summary>
        public int HighestViewedFloor()
        {
            int highest = 0;
            foreach (StartHouse house in _houses)
            {
                highest = Math.Max(highest, house.ViewedFloor);
            }

            return highest;
        }

        /// <summary>Whether a point is inside a house that is opened up on just that floor.</summary>
        public bool IsOnViewedFloor(Vector3 point)
        {
            StartHouse house = At(point);
            return house != null && house.ViewedFloor == house.Frame.FloorOf(point);
        }

        /// <summary>Like <see cref="IsOnViewedFloor(Vector3)"/>, and how high that floor's surface is.</summary>
        public bool TryFindViewedFloor(Vector3 point, out float heightMetres)
        {
            bool isInView = IsOnViewedFloor(point);
            heightMetres = isInView ? At(point).Frame.LevelHeight(FloorOf(point)) : 0f;
            return isInView;
        }

        /// <summary>Whether a door hangs on the floor in view of its house, or on the ground floor of one shown whole.</summary>
        public bool IsOnViewedFloor(Door door)
        {
            return door.Floor == Math.Max(0, HouseOf(door).ViewedFloor);
        }

        private StartHouse HouseOf(Door door)
        {
            foreach (StartHouse house in _houses)
            {
                if (house.Parts.HasDoorIn(door.Doorway))
                {
                    return house;
                }
            }

            throw new ArgumentException("The door hangs in none of the walkable houses.", nameof(door));
        }

        /// <summary>Whether a point is on a floor that its house's cutaway hides now.</summary>
        public bool IsCutAwayAt(Vector3 point)
        {
            StartHouse house = At(point);
            return house != null && house.IsCutAwayAt(point);
        }
    }
}

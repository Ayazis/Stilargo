using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Gathers everything in one house that can be pointed at, each on its own model.</summary>
    public sealed class InteractionSpots
    {
        private const float BoxWidthMetres = 1f;
        private const float Half = 0.5f;

        private readonly List<InteractionSpot> _spots = new List<InteractionSpot>();
        private readonly StartHouse _house;
        private readonly StartHouseLook _look;

        public InteractionSpots(StartHouse house, StartHouseLook look)
        {
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _look = look ?? throw new ArgumentNullException(nameof(look));
        }

        public IReadOnlyList<InteractionSpot> All => _spots;

        public InteractionSpots AddDoors(DoorMenu menu)
        {
            foreach (Door door in menu.Doors.All.Where(door => _house.Parts.HasDoorIn(door.Doorway)))
            {
                GameObject leaves = _house.Parts.DoorIn(door.Doorway).Visual.gameObject;
                _spots.Add(InteractionSpot.OnModel(new DoorInteraction(menu, door), leaves));
            }

            return this;
        }

        public InteractionSpots AddContainers(RoomSearchMenu menu, HouseSearch search, SearchViews views)
        {
            foreach (RoomSearch room in search.Rooms)
            {
                foreach (SearchContainer item in room.Containers.Where(item => _house.Frame.Contains(item.Centre.ToUnity())))
                {
                    var interaction = new ContainerInteraction(menu, item);
                    _spots.Add(views.TryGetModel(item, out GameObject model)
                        ? InteractionSpot.OnModel(interaction, model)
                        : InteractionSpot.InBox(interaction, BoxOf(item)));
                }
            }

            return this;
        }

        private Bounds BoxOf(SearchContainer item)
        {
            float height = item.IsCupboard ? _look.TallFurnitureMetres : _look.LowFurnitureMetres;
            return new Bounds(item.Centre.ToUnity() + (Vector3.up * (height * Half)), new Vector3(BoxWidthMetres, height, BoxWidthMetres));
        }
    }
}

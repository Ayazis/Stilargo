using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.City;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Rendering;
using Stilargo.Core.Scenarios;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>
    /// The light of a scenario with a flashlight, instead of <see cref="RoomLantern"/>: dark houses, a glow round each
    /// soldier, their flashlights, and the one that lies on the floor.
    /// </summary>
    public sealed class HouseLights
    {
        // A cell counts as walkable when the NavMesh lies this close to its middle.
        private const float OnCellMetres = 0.1f;
        private const float NavMeshSampleMetres = 0.5f;

        private readonly Transform _root;
        private readonly LightingOptions _lighting;
        private readonly WalkableHouses _houses;
        private readonly FlashlightModels _models = FlashlightModels.Load();
        private readonly DarkHouses _darkHouses;
        private readonly SoldierLights _soldierLights;

        public HouseLights(Transform parent, LightingOptions lighting, WalkableHouses houses, IReadOnlyList<ICombatTarget> soldiers)
        {
            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
            _lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            _root = new GameObject("House lights").transform;
            _root.SetParent(parent, false);
            _darkHouses = _root.gameObject.AddComponent<DarkHouses>();
            _darkHouses.Construct(lighting);
            _soldierLights = _root.gameObject.AddComponent<SoldierLights>();
            _soldierLights.Construct(lighting, soldiers, houses, _models);
        }

        /// <summary>Keeps the moon and the street lamps out of the houses while they are opened up.</summary>
        public HouseLights WithShade(StartHouseLook look, HouseDoors doors)
        {
            foreach (StartHouse house in _houses.All)
            {
                _darkHouses.Add(house, new HouseShade(house, look).Build(doors));
            }

            return this;
        }

        /// <summary>A peeking soldier's beam starts past the door they peek at.</summary>
        public void WatchPeeking(Peeking peeking)
        {
            _soldierLights.WatchPeeking(peeking);
        }

        /// <summary>Lays a flashlight that is on in the house's start room, a few steps from the soldier.</summary>
        public FloorFlashlightView LayFlashlight(StartHouse house, Vector3 soldier)
        {
            InteriorLayout layout = house.Layout;
            var placement = new FlashlightPlacement(layout.Ground.FreeCells(layout.StartRoom), house.Frame.CellMetres);
            IReadOnlyList<GridPosition> cells = placement.CellsFor(house.Frame.CellOf(soldier));
            int walkable = Enumerable.Range(0, cells.Count).FirstOrDefault(index => IsWalkable(house.Frame.CellCentre(cells[index], 0)));
            GridPosition cell = cells[walkable];
            var holder = new GameObject("Flashlight on the floor");
            holder.transform.SetParent(_root, false);
            FloorFlashlightView view = holder.AddComponent<FloorFlashlightView>();
            view.Construct(new FloorFlashlight(house.Frame.CellCentre(cell, 0).ToNumerics()), _lighting, _houses);
            view.Lay(_models, house.Frame.CellCentre(placement.AimFrom(cell), 0));
            return view;
        }

        /// <summary>Lights a find that lies in plain sight until it is taken.</summary>
        public void GlowOver(SearchContainer find)
        {
            GlowOver(find.Centre.ToUnity(), () => !find.IsEmpty);
        }

        /// <summary>Lights a point for as long as <paramref name="isWanted"/> says so.</summary>
        public void GlowOver(Vector3 point, Func<bool> isWanted)
        {
            var holder = new GameObject("Glow over a find");
            holder.transform.SetParent(_root, false);
            holder.AddComponent<FindGlow>().Construct((point, isWanted), _lighting, _houses);
        }

        private static bool IsWalkable(Vector3 point)
        {
            return NavMesh.SamplePosition(point, out NavMeshHit hit, NavMeshSampleMetres, NavMesh.AllAreas)
                && Vector2.Distance(new Vector2(hit.position.x, hit.position.z), new Vector2(point.x, point.z)) <= OnCellMetres;
        }
    }
}

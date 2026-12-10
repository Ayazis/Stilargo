using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Garrison;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>
    /// Finds what is under the pointer: one of the player's units, an enemy (rival soldier or mutant) or a building.
    /// Dead units and enemies hidden in the fog don't count. A building's collider is an invisible box, so the
    /// building is found by its plot and outlined through its model.
    /// </summary>
    public sealed class HoverPicker
    {
        private readonly UnityEngine.Camera _camera;
        private readonly GarrisonDirectory _buildings;
        private readonly IReadOnlyDictionary<GridPosition, GameObject> _buildingModels;
        private readonly HighlightRenderers _looks;

        public HoverPicker(UnityEngine.Camera camera, GarrisonDirectory buildings, IReadOnlyDictionary<GridPosition, GameObject> buildingModels)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            _camera = camera;
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _buildingModels = buildingModels ?? throw new ArgumentNullException(nameof(buildingModels));
            _looks = new HighlightRenderers();
        }

        /// <summary>The renderers of each object this picker hands out, shared with whoever draws the highlight.</summary>
        public HighlightRenderers Looks => _looks;

        public HoverTarget Pick(Vector2 screenPoint)
        {
            Ray ray = _camera.ScreenPointToRay(screenPoint);
            if (!Physics.Raycast(ray, out RaycastHit hit))
            {
                return HoverTarget.Nothing;
            }

            CombatUnit unit = hit.collider.GetComponentInParent<CombatUnit>();
            if (unit != null)
            {
                return UnitTarget(unit);
            }

            return BuildingTarget(hit.point);
        }

        /// <summary>The model of the building on <paramref name="building"/>'s plot; false for a plot without one.</summary>
        public bool TryFindModel(GarrisonBuilding building, out GameObject model)
        {
            return _buildingModels.TryGetValue(building.Plot.Area.Min, out model) && model != null;
        }

        private HoverTarget UnitTarget(CombatUnit unit)
        {
            if (!unit.IsAlive || !IsShown(unit.gameObject))
            {
                return HoverTarget.Nothing;
            }

            bool isOwn = unit.GetComponent<SelectableUnit>() != null;
            return new HoverTarget(unit.gameObject, isOwn ? HoverKind.OwnUnit : HoverKind.Enemy);
        }

        private HoverTarget BuildingTarget(Vector3 point)
        {
            if (!_buildings.TryFindBuildingAt(point.x, point.z, out GarrisonBuilding building) || !TryFindModel(building, out GameObject model))
            {
                return HoverTarget.Nothing;
            }

            return new HoverTarget(model, HoverKind.Building);
        }

        // The fog hides an enemy by switching its renderers off; one still drawn means the player can see it.
        private bool IsShown(GameObject unit)
        {
            foreach (Renderer renderer in _looks.Of(unit))
            {
                if (renderer != null && renderer.enabled)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

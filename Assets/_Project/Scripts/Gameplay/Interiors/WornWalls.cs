using System;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The full-height models of one kind of wall, for each way it has aged.</summary>
    [Serializable]
    public sealed class WornWalls
    {
        [SerializeField] private ModuleSet _held = new ModuleSet();
        [SerializeField] private ModuleSet _edge = new ModuleSet();
        [SerializeField] private ModuleSet _island = new ModuleSet();
        [SerializeField] private ModuleSet _bare = new ModuleSet();
        [SerializeField] private ModuleSet _holed = new ModuleSet();

        // Only inner walls have a hole beside plaster that runs on.
        [SerializeField] private ModuleSet _heldHoled = new ModuleSet();
        [SerializeField] private ModuleSet _edgeHoled = new ModuleSet();

        // Only the top storey stands under the open sky.
        [SerializeField] private ModuleSet _ruined = new ModuleSet();

        public bool IsAssigned => _held.IsAssigned && _edge.IsAssigned && _island.IsAssigned && _bare.IsAssigned && _holed.IsAssigned;

        public bool HasHolesInPlaster => _heldHoled.IsAssigned && _edgeHoled.IsAssigned;

        public bool HasRuins => _ruined.IsAssigned;

        public GameObject Pick(int cells, WallWear wear)
        {
            return SetOf(wear.Kind).Pick(cells, wear.Variant);
        }

        private ModuleSet SetOf(WallWearKind kind)
        {
            switch (kind)
            {
                case WallWearKind.Held:
                    return _held;
                case WallWearKind.Edge:
                    return _edge;
                case WallWearKind.Island:
                    return _island;
                case WallWearKind.Bare:
                    return _bare;
                case WallWearKind.Holed:
                    return _holed;
                case WallWearKind.HeldHoled:
                    return _heldHoled;
                case WallWearKind.EdgeHoled:
                    return _edgeHoled;
                case WallWearKind.Ruined:
                    return _ruined;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "No wall models for this wear.");
            }
        }
    }
}

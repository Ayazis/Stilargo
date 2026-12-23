using System;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The full-height models of one kind of wall, for each way its plaster has aged.</summary>
    [Serializable]
    public sealed class WornWalls
    {
        [SerializeField] private ModuleSet _calm = new ModuleSet();
        [SerializeField] private ModuleSet _broken = new ModuleSet();

        // Only outer walls meet at a corner of the house.
        [SerializeField] private ModuleSet _corner = new ModuleSet();

        public bool IsAssigned => _calm.IsAssigned && _broken.IsAssigned;

        public bool HasCorners => _corner.IsAssigned;

        public GameObject Pick(int cells, WallWear wear)
        {
            return SetOf(wear.Kind).Pick(cells, wear.Variant);
        }

        private ModuleSet SetOf(WallWearKind kind)
        {
            switch (kind)
            {
                case WallWearKind.Calm:
                    return _calm;
                case WallWearKind.Broken:
                    return _broken;
                case WallWearKind.Corner:
                    return _corner;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "No wall models for this wear.");
            }
        }
    }
}

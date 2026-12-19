using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Whether anyone alive stands in a doorway, where a shutting door would trap them in its obstacle.</summary>
    public sealed class DoorwayOccupancy
    {
        // About a body's width plus the obstacle's depth on either side of the wall.
        private const float OccupiedRadiusMetres = 0.7f;

        private readonly IReadOnlyList<IReadOnlyList<ICombatTarget>> _groups;

        public DoorwayOccupancy(IReadOnlyList<IReadOnlyList<ICombatTarget>> groups)
        {
            _groups = groups ?? throw new ArgumentNullException(nameof(groups));
        }

        public bool IsOccupied(Door door)
        {
            foreach (IReadOnlyList<ICombatTarget> group in _groups)
            {
                foreach (ICombatTarget body in group)
                {
                    if (body.IsAlive && door.Spot.GroundDistanceTo(body.Position) <= OccupiedRadiusMetres)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}

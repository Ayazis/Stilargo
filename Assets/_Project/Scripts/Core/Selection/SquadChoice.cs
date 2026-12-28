using System;
using System.Linq;
using System.Numerics;

namespace Stilargo.Core.Selection
{
    /// <summary>Picks who of the selected soldiers does a job for one, so a squad takes the same clicks as a single soldier.</summary>
    public static class SquadChoice
    {
        /// <summary>The nearest selected soldier who can do it; when nobody can, simply the nearest. Null without a selection.</summary>
        public static ISelectable NearestTo(this UnitSelection selection, Vector3 point, Func<ISelectable, bool> canDoIt)
        {
            if (selection == null)
            {
                throw new ArgumentNullException(nameof(selection));
            }

            return selection.Selected
                .OrderByDescending(canDoIt)
                .ThenBy(unit => Vector3.DistanceSquared(unit.Position, point))
                .FirstOrDefault();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// Soldiers run through an open door and slam it behind them with one order. The slam happens as soon as all of
    /// them are through and the doorway is clear; any other order takes a soldier out of it.
    /// </summary>
    public sealed class DoorSlamming
    {
        // Past the doorway itself, yet still within reach of the door.
        private const float RunPastShareOfReach = 0.75f;

        // Who goes first runs on a little, so the others aren't left standing in the doorway.
        private const float RankSpacingMetres = 0.9f;
        private const int DeepestRank = 2;

        private readonly DoorActions _actions;
        private readonly DoorSettings _settings;
        private readonly Dictionary<ISelectable, PendingSlam> _pending = new Dictionary<ISelectable, PendingSlam>();

        public DoorSlamming(DoorActions actions, DoorSettings settings)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>The last one through stops within reach of the door and slams it.</summary>
        public void RunThrough(IEnumerable<ISelectable> units, Door door)
        {
            List<ISelectable> runners = units.Where(unit => _actions.CanSlam(unit, door))
                .OrderByDescending(unit => door.Spot.GroundDistanceTo(unit.Position)).ToList();
            if (runners.Count == 0)
            {
                return;
            }

            float farSide = -door.Spot.SideOf(runners[runners.Count - 1].Position);
            for (int rank = 0; rank < runners.Count; rank++)
            {
                float metresPast = (_settings.UseReachMetres * RunPastShareOfReach) + (Math.Min(rank, DeepestRank) * RankSpacingMetres);
                RunTo(runners[rank], door, farSide, metresPast);
            }
        }

        /// <summary>Call every frame.</summary>
        public void Tick()
        {
            foreach (KeyValuePair<ISelectable, PendingSlam> pair in _pending.ToList())
            {
                ISelectable unit = pair.Key;
                PendingSlam slam = pair.Value;
                bool isCancelled = unit.Orders.OrdersGiven != slam.OrdersGiven || !_actions.CanSlam(unit, slam.Door);
                if (isCancelled || IsThrough(unit, slam) && !IsAnyoneComing(slam.Door) && _actions.TrySlam(unit, slam.Door))
                {
                    _pending.Remove(unit);
                }
            }
        }

        private void RunTo(ISelectable unit, Door door, float farSide, float metresPast)
        {
            _actions.Choose(unit, Posture.Standing);
            unit.Orders.MoveTo(door.Spot.Centre + (door.Spot.Across * (farSide * metresPast)));
            unit.Orders.Jog();
            _pending[unit] = new PendingSlam(door, farSide, unit.Orders.OrdersGiven);
        }

        // One who stopped short of the door isn't waited for.
        private bool IsAnyoneComing(Door door)
        {
            return _pending.Any(pair => pair.Value.Door == door && !IsThrough(pair.Key, pair.Value) && !pair.Key.Orders.IsIdle);
        }

        private static bool IsThrough(ISelectable unit, PendingSlam slam)
        {
            return slam.Door.Spot.SideOf(unit.Position) == slam.FarSide;
        }
    }
}

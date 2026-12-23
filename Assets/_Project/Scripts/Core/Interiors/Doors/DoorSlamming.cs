using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// A soldier runs through an open door and slams it behind them with one order. The slam happens as soon as
    /// they are through and the doorway is clear; any other order cancels it.
    /// </summary>
    public sealed class DoorSlamming
    {
        // Past the doorway itself, yet still within reach of the door.
        private const float RunPastShareOfReach = 0.75f;

        private readonly DoorActions _actions;
        private readonly DoorSettings _settings;
        private readonly Dictionary<ISelectable, PendingSlam> _pending = new Dictionary<ISelectable, PendingSlam>();

        public DoorSlamming(DoorActions actions, DoorSettings settings)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void RunThrough(ISelectable unit, Door door)
        {
            if (!_actions.CanSlam(unit, door))
            {
                return;
            }

            float farSide = -door.Spot.SideOf(unit.Position);
            float distance = farSide * _settings.UseReachMetres * RunPastShareOfReach;
            _actions.Choose(unit, Posture.Standing);
            unit.Orders.MoveTo(door.Spot.Centre + (door.Spot.Across * distance));
            unit.Orders.Jog();
            _pending[unit] = new PendingSlam(door, farSide, unit.Orders.OrdersGiven);
        }

        /// <summary>Call every frame.</summary>
        public void Tick()
        {
            foreach (KeyValuePair<ISelectable, PendingSlam> pair in _pending.ToList())
            {
                ISelectable unit = pair.Key;
                PendingSlam slam = pair.Value;
                bool isCancelled = unit.Orders.OrdersGiven != slam.OrdersGiven || !_actions.CanSlam(unit, slam.Door);
                bool isThrough = slam.Door.Spot.SideOf(unit.Position) == slam.FarSide;
                if (isCancelled || isThrough && _actions.TrySlam(unit, slam.Door))
                {
                    _pending.Remove(unit);
                }
            }
        }
    }
}

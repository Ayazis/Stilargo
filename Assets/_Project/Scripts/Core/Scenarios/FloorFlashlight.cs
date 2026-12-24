using System;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Scenarios
{
    /// <summary>A flashlight lying on the floor, switched on, until the first soldier who reaches it takes it along.</summary>
    public sealed class FloorFlashlight
    {
        private const float ReachMetres = 1.25f;

        // Units stand with their middle about a metre above the floor; a whole storey up or down is out of reach.
        private const float ReachUpMetres = 2f;

        public FloorFlashlight(Vector3 position)
        {
            Position = position;
        }

        public event Action Taken;

        public Vector3 Position { get; }

        public bool IsTaken { get; private set; }

        public bool InReach(Vector3 point)
        {
            Vector3 offset = point - Position;
            return MathF.Abs(offset.Y) <= ReachUpMetres && new Vector2(offset.X, offset.Z).Length() <= ReachMetres;
        }

        /// <summary>A soldier with a flashlight, or without anything to carry it in, has no use for it.</summary>
        public bool CanBeTakenBy(UnitCombat soldier)
        {
            return !IsTaken && soldier != null && soldier.Gear != null && !soldier.Gear.HasFlashlight;
        }

        public void GiveTo(UnitCombat soldier)
        {
            if (!CanBeTakenBy(soldier))
            {
                throw new InvalidOperationException("This soldier can't take the flashlight.");
            }

            IsTaken = true;
            soldier.Gear.TakeFlashlight();
            soldier.UseHands(HandAction.PickUp, Position);
            Taken?.Invoke();
        }
    }
}

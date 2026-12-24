using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>What a mutant is up to this frame, as far as doors and windows care.</summary>
    public readonly struct BasherState
    {
        private BasherState(Vector3 position, int floor, Vector3 goal, (bool isHunting, bool isStuck, bool isBesieging) mood)
        {
            Position = position;
            Floor = floor;
            Goal = goal;
            IsHunting = mood.isHunting;
            IsStuck = mood.isStuck;
            IsBesieging = mood.isBesieging;
        }

        public Vector3 Position { get; }

        public int Floor { get; }

        /// <summary>Where the mutant wants to get to; only meaningful while <see cref="IsHunting"/>.</summary>
        public Vector3 Goal { get; }

        public bool IsHunting { get; }

        /// <summary>True when the mutant has stopped moving, e.g. at the end of a path cut short by a shut door.</summary>
        public bool IsStuck { get; }

        public bool IsBesieging { get; }

        public static BasherState Hunting(Vector3 position, int floor, Vector3 goal, bool isStuck)
        {
            return new BasherState(position, floor, goal, (true, isStuck, false));
        }

        /// <summary>A hunting mutant that was sent at a house and won't rest until it is where it was sent.</summary>
        public static BasherState Besieging(Vector3 position, int floor, Vector3 goal, bool isStuck)
        {
            return new BasherState(position, floor, goal, (true, isStuck, true));
        }

        public static BasherState Idle(Vector3 position, int floor)
        {
            return new BasherState(position, floor, position, (false, false, false));
        }
    }
}

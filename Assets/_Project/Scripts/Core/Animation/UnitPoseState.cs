namespace Stilargo.Core.Animation
{
    /// <summary>
    /// The Animator state that plays a pose. A unit without a gun stands and crouches with empty hands, and never
    /// aims; it moves in the same state as an armed one, which only lays the rifle pose over it.
    /// </summary>
    public static class UnitPoseState
    {
        public const string UnarmedIdle = "IdleUnarmed";
        public const string UnarmedCrouch = "CrouchUnarmed";

        /// <summary>Walking and running with a wounded leg, armed or not.</summary>
        public const string Limp = "Limp";

        /// <summary>Standing with the weight off a wounded leg.</summary>
        public const string LimpIdle = "LimpIdle";

        /// <summary>Climbing over a window sill; follows <see cref="ClimbProgressParameter"/> instead of time.</summary>
        public const string Climb = "Climb";
        public const string ClimbProgressParameter = "ClimbProgress";

        /// <summary>Sitting on something low, such as a seat in a boat.</summary>
        public const string Sit = "Sit";

        /// <summary>The state for someone with a wounded leg; those who crouch, aim or hold a gun ready don't show it.</summary>
        public static string NameForLimping(UnitPose pose, bool isArmed)
        {
            if (pose == UnitPose.Run)
            {
                return Limp;
            }

            return pose == UnitPose.Idle && !isArmed ? LimpIdle : NameFor(pose, isArmed);
        }

        public static string NameFor(UnitPose pose, bool isArmed)
        {
            if (isArmed || pose == UnitPose.Run)
            {
                return pose.ToString();
            }

            return pose == UnitPose.Crouch ? UnarmedCrouch : UnarmedIdle;
        }
    }
}

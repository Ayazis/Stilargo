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

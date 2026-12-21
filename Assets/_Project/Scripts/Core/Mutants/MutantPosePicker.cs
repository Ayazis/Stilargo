namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// Picks a mutant's pose: lying down beats everything, then moving (so the feet never slide in a standing
    /// clip), then flinching from a hit, turning to face prey, attacking, else idle.
    /// </summary>
    public sealed class MutantPosePicker
    {
        // Below this a mutant reads as standing.
        private const float WalkThresholdMetresPerSecond = 0.15f;

        public MutantPose Pick(MutantPoseInput input)
        {
            if (input.IsDown)
            {
                return input.IsTakenDown ? MutantPose.Takedown : MutantPose.Death;
            }

            if (input.SpeedMetresPerSecond >= WalkThresholdMetresPerSecond)
            {
                return MutantPose.Walk;
            }

            if (input.IsReactingToHit)
            {
                return MutantPose.Hit;
            }

            if (input.IsTurning)
            {
                return MutantPose.Turn;
            }

            return input.IsAttacking ? MutantPose.Attack : MutantPose.Idle;
        }
    }
}

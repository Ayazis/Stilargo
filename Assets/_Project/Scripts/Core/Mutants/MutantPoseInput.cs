namespace Stilargo.Core.Mutants
{
    /// <summary>What a mutant is doing this frame, as far as its pose cares.</summary>
    public struct MutantPoseInput
    {
        public float SpeedMetresPerSecond { get; set; }

        public bool IsDown { get; set; }

        public bool IsTakenDown { get; set; }

        public bool IsReactingToHit { get; set; }

        public bool IsTurning { get; set; }

        public bool IsAttacking { get; set; }
    }
}

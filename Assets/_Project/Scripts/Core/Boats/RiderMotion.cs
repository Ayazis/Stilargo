namespace Stilargo.Core.Boats
{
    /// <summary>What someone taking the boat does at one moment.</summary>
    public readonly struct RiderMotion
    {
        public RiderMotion(float alongMetres, float heightMetres, int facing)
        {
            AlongMetres = alongMetres;
            HeightMetres = heightMetres;
            Facing = facing;
            WalkMetresPerSecond = 0f;
            Sitting = 0f;
            IsRowing = false;
        }

        private RiderMotion(RiderMotion other, float walkMetresPerSecond, (float Share, bool IsRowing) seat)
            : this(other.AlongMetres, other.HeightMetres, other.Facing)
        {
            WalkMetresPerSecond = walkMetresPerSecond;
            Sitting = seat.Share;
            IsRowing = seat.IsRowing;
        }

        /// <summary>From the middle of the boat, positive towards the bank it is going to.</summary>
        public float AlongMetres { get; }

        /// <summary>The feet, above the water.</summary>
        public float HeightMetres { get; }

        /// <summary>1 for looking ahead, -1 for looking back.</summary>
        public int Facing { get; }

        /// <summary>Zero for someone who stands or sits.</summary>
        public float WalkMetresPerSecond { get; }

        /// <summary>0 standing, 1 seated, and in between for sitting down and getting up.</summary>
        public float Sitting { get; }

        /// <summary>Has both hands on the oars.</summary>
        public bool IsRowing { get; }

        public RiderMotion Walking(float metresPerSecond)
        {
            return new RiderMotion(this, metresPerSecond, default);
        }

        public RiderMotion Seated(float share, bool isRowing)
        {
            return new RiderMotion(this, 0f, (share, isRowing));
        }
    }
}

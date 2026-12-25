namespace Stilargo.Core.Animation
{
    /// <summary>What decides how a soldier lies: the posture ordered, and what it is doing meanwhile.</summary>
    public readonly struct ProneInput
    {
        public ProneInput(bool wantsProne, bool isMoving, bool isArmed)
        {
            WantsProne = wantsProne;
            IsMoving = isMoving;
            IsArmed = isArmed;
        }

        public bool WantsProne { get; }
        public bool IsMoving { get; }
        public bool IsArmed { get; }
    }
}

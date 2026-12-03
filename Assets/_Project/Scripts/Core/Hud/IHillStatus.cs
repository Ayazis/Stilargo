namespace Stilargo.Core.Hud
{
    /// <summary>
    /// What the HUD needs to know about the hill. Step 10 implements it; until then <see cref="NoHillStatus"/> stands in.
    /// </summary>
    public interface IHillStatus
    {
        /// <summary>True while there is a match timer the HUD should show.</summary>
        bool IsActive { get; }

        /// <summary>How long the match still runs before territory decides it.</summary>
        float SecondsRemaining { get; }
    }
}

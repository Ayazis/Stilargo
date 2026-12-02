namespace Stilargo.Core.Hud
{
    /// <summary>Hands the player's side to the AI and back, from the settings page.</summary>
    public interface IAiVsAiToggle
    {
        /// <summary>True while the AI commands the player's side.</summary>
        bool IsOn { get; }

        void Toggle();
    }
}

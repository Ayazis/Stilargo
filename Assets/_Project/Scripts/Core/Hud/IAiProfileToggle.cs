namespace Stilargo.Core.Hud
{
    /// <summary>Cycles one side's AI through its styles and difficulties from the settings page.</summary>
    public interface IAiProfileToggle
    {
        string StyleName { get; }

        string DifficultyName { get; }

        void NextStyle();

        void NextDifficulty();
    }
}

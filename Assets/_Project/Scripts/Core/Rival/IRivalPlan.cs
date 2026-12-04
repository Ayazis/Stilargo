namespace Stilargo.Core.Rival
{
    /// <summary>What an AI commander is doing right now, as the HUD shows it.</summary>
    public interface IRivalPlan
    {
        /// <summary>True once every unit of its squad is dead.</summary>
        bool IsDefeated { get; }

        /// <summary>The current strategy's name; empty before the commander starts.</summary>
        string PlanName { get; }
    }
}

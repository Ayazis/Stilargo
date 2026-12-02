namespace Stilargo.Core.Rival
{
    /// <summary>
    /// One thing the rival can set its squad to. Each strategy says how much it is wanted right now; the brain runs
    /// the best one. A new behaviour is a new type in <see cref="RivalStrategySet"/>, not another branch in the brain.
    /// </summary>
    public interface IRivalStrategy
    {
        /// <summary>Short display name, e.g. for the HUD.</summary>
        string Name { get; }

        /// <summary>How much the rival wants this now, from 0 (pointless or impossible) up; higher wins.</summary>
        float Score(RivalWorld world);

        /// <summary>Called when the brain switches to this strategy; picks its target and gives first orders.</summary>
        void Enter(RivalWorld world);

        /// <summary>Gives follow-up orders, e.g. to units that arrived, joined or were hurt.</summary>
        void Tick(RivalWorld world, float deltaSeconds);
    }
}

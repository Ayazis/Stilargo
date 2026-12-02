namespace Stilargo.Core.Rival
{
    /// <summary>Decides what the rival buys; the brain asks it each time it reconsiders its strategy.</summary>
    public interface IRivalSpender
    {
        void Spend(RivalWorld world);
    }
}

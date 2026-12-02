using Stilargo.Core.Rival;

namespace Stilargo.Tests.EditMode.Rival
{
    /// <summary>Buys nothing; counts how often the brain asked.</summary>
    internal sealed class FakeRivalSpender : IRivalSpender
    {
        public int Calls { get; private set; }

        public void Spend(RivalWorld world)
        {
            Calls++;
        }
    }
}

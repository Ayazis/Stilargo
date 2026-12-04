using Stilargo.Core.Rival;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class FakeRivalPlan : IRivalPlan
    {
        public FakeRivalPlan(string planName)
        {
            PlanName = planName;
        }

        public bool IsDefeated { get; set; }

        public string PlanName { get; }
    }
}

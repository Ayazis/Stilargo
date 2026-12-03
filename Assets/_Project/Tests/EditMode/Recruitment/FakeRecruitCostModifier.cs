using Stilargo.Core.Recruitment;

namespace Stilargo.Tests.EditMode.Recruitment
{
    /// <summary>A fixed recruit price multiplier.</summary>
    public sealed class FakeRecruitCostModifier : IRecruitCostModifier
    {
        public FakeRecruitCostModifier(float multiplier)
        {
            CostMultiplier = multiplier;
        }

        public float CostMultiplier { get; }
    }
}

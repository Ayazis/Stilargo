namespace Stilargo.Core.Recruitment
{
    /// <summary>Scales what a recruit costs one side, e.g. less while it holds a tavern.</summary>
    public interface IRecruitCostModifier
    {
        /// <summary>1 leaves the price as it is.</summary>
        float CostMultiplier { get; }
    }
}

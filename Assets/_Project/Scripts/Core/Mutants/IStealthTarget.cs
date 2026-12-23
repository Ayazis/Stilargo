namespace Stilargo.Core.Mutants
{
    /// <summary>How easy a target is to spot.</summary>
    public interface IStealthTarget
    {
        float VisibilityMultiplier { get; }
    }
}

namespace Stilargo.Core.Mutants
{
    /// <summary>How easy a target is to spot and how far its current footsteps carry.</summary>
    public interface IStealthTarget
    {
        float VisibilityMultiplier { get; }

        float NoiseRadiusMetres { get; }
    }
}

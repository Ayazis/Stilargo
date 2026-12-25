namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// How the canal and the ponds behave. Basic water only looks like water; from High on it is simulated, so whatever
    /// lands, floats or sails in it makes waves. Ultra simulates finer waves.
    /// </summary>
    public enum WaterQuality
    {
        Basic,
        High,
        Ultra
    }
}

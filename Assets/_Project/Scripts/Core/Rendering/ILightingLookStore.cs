namespace Stilargo.Core.Rendering
{
    /// <summary>Keeps the look the player tuned in the lighting menu between sessions.</summary>
    public interface ILightingLookStore
    {
        /// <summary>False when no look is saved.</summary>
        bool TryLoad(out LightingPreset look);

        void Save(LightingPreset look);

        void Forget();
    }
}

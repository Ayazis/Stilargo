namespace Stilargo.Core.Rendering
{
    /// <summary>For photo tours: always starts from the configured preset, and leaves the player's saved look untouched.</summary>
    public sealed class NoSavedLightingLook : ILightingLookStore
    {
        public bool TryLoad(out LightingPreset look)
        {
            look = null;
            return false;
        }

        public void Save(LightingPreset look)
        {
        }

        public void Forget()
        {
        }
    }
}

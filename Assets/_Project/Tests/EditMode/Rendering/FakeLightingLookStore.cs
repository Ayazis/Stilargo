using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    internal sealed class FakeLightingLookStore : ILightingLookStore
    {
        public LightingPreset Saved { get; set; }

        public bool TryLoad(out LightingPreset look)
        {
            look = Saved;
            return Saved != null;
        }

        public void Save(LightingPreset look)
        {
            Saved = look;
        }

        public void Forget()
        {
            Saved = null;
        }
    }
}

using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class FakeAiVsAiToggle : IAiVsAiToggle
    {
        public bool IsOn { get; private set; }

        public void Toggle()
        {
            IsOn = !IsOn;
        }
    }
}

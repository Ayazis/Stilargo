using Stilargo.Core.Garrison;

namespace Stilargo.Tests.EditMode.Garrison
{
    public sealed class FakeGarrisonSeat : IGarrisonSeat
    {
        public GarrisonSlot CurrentSlot { get; set; }
    }
}

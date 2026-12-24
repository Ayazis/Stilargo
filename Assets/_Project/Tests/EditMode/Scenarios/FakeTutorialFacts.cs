using Stilargo.Core.Scenarios.Tutorial;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class FakeTutorialFacts : ITutorialFacts
    {
        public bool HasWalked { get; set; }

        public bool HasMovedCamera { get; set; }

        public bool HasPeeked { get; set; }

        public bool HasSneaked { get; set; }

        public bool HasThrown { get; set; }

        public bool HasDarkened { get; set; }

        public bool IsHunted { get; set; }

        public bool HasTakenDown { get; set; }

        public bool HasPlanks { get; set; }

        public bool HasBarricaded { get; set; }

        public bool HasLeftHouse { get; set; }

        public bool CanCarryBody { get; set; }

        public bool IsCarryingBody { get; set; }

        public bool IsTalking { get; set; }

        public string WayToPharmacy => "over there";

        public string WayHome => "back there";
    }
}

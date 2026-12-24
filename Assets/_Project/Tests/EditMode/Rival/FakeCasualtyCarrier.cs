using Stilargo.Core.Injuries;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class FakeCasualtyCarrier : ICasualtyCarrier
    {
        public bool IsCarrying { get; set; }

        /// <summary>Set by the test when the unit stands next to a downed teammate.</summary>
        public bool CanPickUp { get; set; }

        public bool HandlesBody => false;

        public bool CanHideBody => false;

        public void PickUp()
        {
            if (CanPickUp)
            {
                IsCarrying = true;
            }
        }

        public void PutDown()
        {
            IsCarrying = false;
        }
    }
}

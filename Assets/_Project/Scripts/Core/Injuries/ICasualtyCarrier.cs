namespace Stilargo.Core.Injuries
{
    /// <summary>A soldier that can pick up a downed teammate and carry them to a claimed house, where they are saved.</summary>
    public interface ICasualtyCarrier
    {
        bool IsCarrying { get; }

        /// <summary>True when standing, empty-handed and next to a downed teammate nobody carries yet.</summary>
        bool CanPickUp { get; }

        /// <summary>True when what it carries, or would pick up now, is a felled mutant instead of a teammate.</summary>
        bool HandlesBody { get; }

        /// <summary>True when putting down now shuts the body away where nobody finds it.</summary>
        bool CanHideBody { get; }

        void PickUp();

        void PutDown();
    }
}

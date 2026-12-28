namespace Stilargo.Core.Scenarios.Tutorial
{
    /// <summary>What the player has done so far and can do now, as far as the tutorial cares.</summary>
    public interface ITutorialFacts
    {
        bool HasWalked { get; }

        bool HasMovedCamera { get; }

        bool HasPeeked { get; }

        bool HasSneaked { get; }

        bool HasThrown { get; }

        /// <summary>Whether the flashlight was ever switched off.</summary>
        bool HasDarkened { get; }

        /// <summary>True while a mutant is after one of the soldiers.</summary>
        bool IsHunted { get; }

        bool HasTakenDown { get; }

        bool HasPlanks { get; }

        bool HasBarricaded { get; }

        bool HasLeftHouse { get; }

        /// <summary>Whether the way into the pharmacy's storeroom is free, by its key or by force.</summary>
        bool IsStoreroomOpen { get; }

        /// <summary>True while a soldier can pick up a felled mutant.</summary>
        bool CanCarryBody { get; }

        bool IsCarryingBody { get; }

        /// <summary>True while the rival scavenger waits for an answer.</summary>
        bool IsTalking { get; }
    }
}

namespace Stilargo.Core.Scenarios
{
    /// <summary>Where the Pharmacy scenario can start, in the order of the story, to try one part of it.</summary>
    public enum StartPlace
    {
        /// <summary>Hurt in the dark start house: the scenario as it is meant.</summary>
        House,

        /// <summary>At the rowing boat, on the way to the pharmacy.</summary>
        Boat,

        /// <summary>On the street in front of the pharmacy.</summary>
        Pharmacy,

        /// <summary>In the pharmacy's locked storeroom, beside the medicine.</summary>
        Storeroom,

        /// <summary>At the boat on the pharmacy's side, with the medicine.</summary>
        WayBack,

        /// <summary>Beside the companion with the medicine, just before the attack on the house.</summary>
        Home,
    }
}

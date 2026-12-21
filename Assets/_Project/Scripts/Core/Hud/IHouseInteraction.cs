using System.Numerics;

namespace Stilargo.Core.Hud
{
    /// <summary>Something in the start house the player can point at: what a click would do now, and doing it.</summary>
    public interface IHouseInteraction
    {
        /// <summary>False while there is nothing to point at, e.g. out of sight or already emptied.</summary>
        bool IsAvailable { get; }

        /// <summary>True when a left click would do something right now.</summary>
        bool CanClick { get; }

        /// <summary>What a left click does, or the state when it can do nothing.</summary>
        string ClickText { get; }

        /// <summary>True when a right click would do something other than walk there.</summary>
        bool CanRightClick { get; }

        /// <summary>What a right click does, or extra information about the thing; empty when there is none.</summary>
        string DetailText { get; }

        /// <summary>Where the click makes its noise.</summary>
        Vector3 NoiseOrigin { get; }

        /// <summary>How far the click is heard; 0 when a left click makes no noise.</summary>
        float NoiseMetres { get; }

        void Click();

        /// <summary>Does the right-click action; false when there is none, so the click stays a move order.</summary>
        bool TryRightClick();
    }
}

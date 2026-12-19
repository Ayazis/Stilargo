using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>What a door shows: the grey box or an authored model.</summary>
    public interface IDoorLook
    {
        /// <summary>How many barricade boards the look has; they come off one by one.</summary>
        int BoardCount { get; }

        /// <summary>0 is shut, 1 fully open.</summary>
        void SetOpen(float progress);

        void Show(DoorCondition condition);

        void ShowBoards(int count);
    }
}

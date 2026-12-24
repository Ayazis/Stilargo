using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>What a door shows: the grey box or an authored model, and the boards over it.</summary>
    public interface IDoorLook : IBoardsLook
    {
        /// <summary>0 is shut, 1 fully open.</summary>
        void SetOpen(float progress);

        void Show(DoorCondition condition);
    }
}

namespace Stilargo.Core.Garrison
{
    /// <summary>How much of its slots' bonus a building lets its garrison keep, e.g. less while it is used for training.</summary>
    public interface ISlotBonusScale
    {
        /// <summary>1 keeps the full slot bonus, 0 removes it.</summary>
        float SlotBonusShareFor(GarrisonBuilding building);
    }
}

using System;

namespace Stilargo.Core.Garrison
{
    /// <summary>
    /// Stands in for a slot bonus scale that is set up later than the units, like <see cref="BuildingBonusLink"/>:
    /// slots keep their full bonus until <see cref="Use"/> ran.
    /// </summary>
    public sealed class SlotBonusScaleLink : ISlotBonusScale
    {
        private const float FullShare = 1f;

        private ISlotBonusScale _scale;

        public void Use(ISlotBonusScale scale)
        {
            _scale = scale ?? throw new ArgumentNullException(nameof(scale));
        }

        public float SlotBonusShareFor(GarrisonBuilding building)
        {
            return _scale == null ? FullShare : _scale.SlotBonusShareFor(building);
        }
    }
}

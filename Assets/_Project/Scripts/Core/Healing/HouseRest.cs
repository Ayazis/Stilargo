using System;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Healing
{
    /// <summary>
    /// Soldiers garrisoned in a standing house that their side owns slowly recover; anyone sitting in the other
    /// side's house does not. The same rule holds for both sides.
    /// </summary>
    public sealed class HouseRest
    {
        private readonly HouseLedger _ledger;
        private readonly HealingSettings _settings;

        public HouseRest(HouseLedger ledger, HealingSettings settings)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            float fraction = _settings.HouseHealFractionPerSecond * deltaSeconds;
            foreach (ClaimedHouse house in _ledger.Houses)
            {
                if (house.IsAlive && house.Owner.HasValue)
                {
                    HealOccupants(house.Building, house.Owner.Value, fraction);
                }
            }
        }

        private static void HealOccupants(GarrisonBuilding building, Team owner, float fraction)
        {
            foreach (GarrisonSlot slot in building.Slots)
            {
                if (slot.Occupant is IHealable resting && resting.IsOnTeam(owner))
                {
                    resting.HealFraction(fraction);
                }
            }
        }
    }
}

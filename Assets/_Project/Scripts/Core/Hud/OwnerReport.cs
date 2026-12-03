using System;
using System.Linq;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Intel;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The building panel's one-line description when owners are information: the owner (and health) only as far as
    /// the player's team knows them.
    /// </summary>
    public sealed class OwnerReport
    {
        public const string OwnerUnknown = "Owner unknown";

        private const string Separator = " · ";

        private readonly OwnershipIntel _intel;

        public OwnerReport(OwnershipIntel intel)
        {
            _intel = intel ?? throw new ArgumentNullException(nameof(intel));
        }

        public string Describe(ClaimTarget target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            GarrisonBuilding building = target.FocusedBuilding;
            if (building == null)
            {
                return string.Empty;
            }

            int occupied = building.Slots.Count(slot => slot.IsOccupied);
            string garrison = $"{occupied}/{building.Slots.Count} garrisoned";
            string name = building.Plot.Use.ToString();
            if (!_intel.TryGetKnownOwner(building, out KnownOwner owner))
            {
                return string.Join(Separator, name, OwnerUnknown, garrison);
            }

            if (owner.IsOwnedBy(target.Team) && target.TryGetFocusedRecord(out ClaimedHouse house))
            {
                string health = $"{house.CurrentHealth:0}/{house.MaxHealth:0} HP";
                return string.Join(Separator, name, BuildingInfo.Yours, health, garrison);
            }

            return string.Join(Separator, name, OwnerText(owner, target.Team), garrison);
        }

        /// <summary>True when the team believes the focused building is a standing rival house.</summary>
        public bool IsBelievedRival(ClaimTarget target)
        {
            GarrisonBuilding building = target.FocusedBuilding;
            return building != null
                && _intel.TryGetKnownOwner(building, out KnownOwner owner)
                && owner.IsStanding
                && owner.Owner != null
                && owner.Owner != target.Team;
        }

        private static string OwnerText(KnownOwner owner, Team team)
        {
            if (!owner.IsStanding)
            {
                return BuildingInfo.Ruin;
            }

            if (owner.Owner == null)
            {
                return BuildingInfo.Unoccupied;
            }

            return owner.Owner == team ? BuildingInfo.Yours : BuildingInfo.Rival;
        }
    }
}

using System;
using System.Collections.Generic;
using Stilargo.Core.Capture;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// What the claim-and-fortify menu shows and does. It offers a claim whenever the squad stands in an unclaimed
    /// building; once something is claimed it lists the shop's fortifications for the selected house and says why a
    /// purchase did or did not happen.
    /// </summary>
    public sealed class FortifyMenu
    {
        public const string ClaimHint = "Click a building, or garrison units in one, to search and claim it.";
        public const string SelectedClaimHint = "Garrison units in this building to search and claim it.";
        public const string ClaimLabel = "Claim this building";
        public const string SearchLabel = "Search this building";

        private static readonly IReadOnlyDictionary<PurchaseResult, string> ResultMessages = new Dictionary<PurchaseResult, string>
        {
            { PurchaseResult.Built, "Built." },
            { PurchaseResult.NoClaimedHouse, "Claim a house first." },
            { PurchaseResult.HouseDestroyed, "The house is destroyed." },
            { PurchaseResult.NoFreeSlot, "No free spot for that." },
            { PurchaseResult.CannotAfford, "Not enough money." },
            { PurchaseResult.NotConnected, "Cut off from your base: link it through owned blocks first." },
        };

        private readonly ClaimTarget _target;
        private readonly FortificationShop _shop;
        private CaptureReport _captureReport;
        private OwnerReport _ownerReport;
        private BuildingCapture _searchOrders;

        public FortifyMenu(ClaimTarget target, FortificationShop shop, UpkeepMenu upkeep)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _shop = shop ?? throw new ArgumentNullException(nameof(shop));
            Upkeep = upkeep ?? throw new ArgumentNullException(nameof(upkeep));
        }

        public UpkeepMenu Upkeep { get; }

        public bool IsClaimed => _target.IsAnyClaimed;

        /// <summary>True when the squad is garrisoned in an unclaimed building, so claiming would work now.</summary>
        public bool CanClaim => _target.CanClaim;

        /// <summary>True when the menu manages one of the player's houses, so the shop and upkeep apply.</summary>
        public bool HasHouse => _target.SelectedHouse != null;

        /// <summary>True when there is a clicked or garrisoned building to describe.</summary>
        public bool HasFocusedBuilding => _target.FocusedBuilding != null;

        /// <summary>Shown instead of the claim button while claiming is not possible.</summary>
        public bool ShowsClaimHint => !CanClaim && !HasHouse;

        public int OfferCount => _shop.Catalogue.Count;

        public string BuildingInfoText()
        {
            return _ownerReport == null ? BuildingInfo.Describe(_target) : _ownerReport.Describe(_target);
        }

        public string ClaimHintText()
        {
            bool isHeldByRival = _ownerReport == null ? BuildingInfo.IsHeldByRival(_target) : _ownerReport.IsBelievedRival(_target);
            if (isHeldByRival)
            {
                return BuildingInfo.RivalHint;
            }

            GarrisonBuilding building = _target.FocusedBuilding;
            if (_captureReport != null && building != null)
            {
                return _captureReport.Describe(building, _target.Team);
            }

            return _target.IsBuildingSelected ? SelectedClaimHint : ClaimHint;
        }

        /// <summary>Makes the building line show owners only as far as the player's team knows them.</summary>
        public FortifyMenu WithOwnerReport(OwnerReport report)
        {
            _ownerReport = report ?? throw new ArgumentNullException(nameof(report));
            return this;
        }

        /// <summary>Lets the claim hint show the focused building's status and search progress.</summary>
        public FortifyMenu WithCaptureReport(CaptureReport report)
        {
            _captureReport = report ?? throw new ArgumentNullException(nameof(report));
            return this;
        }

        public string HouseHealthText()
        {
            ClaimedHouse house = RequireSelectedHouse();
            string houseName = _target.IsSelectedTheBase ? HudText.BaseName : HudText.HouseName;
            return HudText.HouseHealth(houseName, house.CurrentHealth, house.MaxHealth);
        }

        /// <summary>True when the squad is inside the focused building and could be told to search it now.</summary>
        public bool CanOrderSearch
        {
            get
            {
                GarrisonBuilding building = _target.FocusedBuilding;
                return _searchOrders != null && building != null && _searchOrders.CanOrderSearch(building, _target.Team);
            }
        }

        /// <summary>Lets the menu tell the squad to search the focused building; without it there is no search button.</summary>
        public FortifyMenu WithSearchOrders(BuildingCapture capture)
        {
            _searchOrders = capture ?? throw new ArgumentNullException(nameof(capture));
            return this;
        }

        /// <summary>Tells the squad inside the focused building to clear it room by room; false when it can't now.</summary>
        public bool OrderSearch()
        {
            return CanOrderSearch && _searchOrders.OrderSearch(_target.FocusedBuilding, _target.Team);
        }

        /// <summary>Claims the building holding the most garrisoned units; false when there is none or it is already claimed.</summary>
        public bool TryClaim()
        {
            return _target.TryClaim();
        }

        public string OfferLabel(int index)
        {
            FortificationDefinition offer = OfferAt(index);
            return $"{offer.DisplayName} (${offer.CostMoney})";
        }

        public bool IsOfferAvailable(int index)
        {
            return _shop.Check(_target.SelectedHouse, OfferAt(index)) == PurchaseResult.Built;
        }

        /// <summary>Buys the offer for the selected house and returns a message for the player.</summary>
        public string Buy(int index)
        {
            return ResultMessages[_shop.TryBuy(_target.SelectedHouse, OfferAt(index))];
        }

        private FortificationDefinition OfferAt(int index)
        {
            if (index < 0 || index >= _shop.Catalogue.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "No such offer.");
            }

            return _shop.Catalogue[index];
        }

        private ClaimedHouse RequireSelectedHouse()
        {
            ClaimedHouse house = _target.SelectedHouse;
            if (house == null)
            {
                throw new InvalidOperationException("No house is claimed yet.");
            }

            return house;
        }
    }
}

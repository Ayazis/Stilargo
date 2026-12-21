using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Offers a claim while the squad stands in an unclaimed building. Once a house is claimed it shows the total
    /// income, the selected house's health and upkeep, a repair button and one button per fortification. The building
    /// itself is described by <see cref="BuildingPanel"/> above it; with nothing to claim or manage, the panel hides.
    /// Inside the first house the claim hint stays away; the buttons still show once they can be used.
    /// </summary>
    internal sealed class FortifyPanel : VisualElement
    {
        private readonly HudStyle _style;
        private readonly FortifyMenu _menu;
        private readonly FirstHousePhase _firstHouse;
        private readonly VisualElement _claimSection = new VisualElement();
        private readonly VisualElement _shopSection = new VisualElement();
        private readonly Label _claimHint;
        private readonly Button _claimButton;
        private readonly Button _searchButton;
        private readonly Label _incomeLabel;
        private readonly Label _healthLabel;
        private readonly Label _upkeepLabel;
        private readonly Button _repairButton;
        private readonly Label _messageLabel;
        private readonly List<Button> _offerButtons = new List<Button>();

        public FortifyPanel(HudStyle style, FortifyMenu menu, FirstHousePhase firstHouse)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _firstHouse = firstHouse ?? throw new ArgumentNullException(nameof(firstHouse));
            _claimHint = _style.CreateLabel(FortifyMenu.ClaimHint);
            _incomeLabel = _style.CreateLabel(string.Empty);
            _healthLabel = _style.CreateLabel(string.Empty);
            _upkeepLabel = _style.CreateLabel(string.Empty);
            _messageLabel = _style.CreateLabel(string.Empty);
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _claimButton = _style.CreateButton(FortifyMenu.ClaimLabel, () => _menu.TryClaim());
            _searchButton = _style.CreateButton(FortifyMenu.SearchLabel, () => _menu.OrderSearch());
            _repairButton = _style.CreateButton(UpkeepMenu.NothingToRepairLabel, () => _menu.Upkeep.Repair());

            _claimSection.Add(_claimHint);
            _claimSection.Add(_searchButton);
            _claimSection.Add(_claimButton);
            _shopSection.Add(_incomeLabel);
            _shopSection.Add(_healthLabel);
            _shopSection.Add(_upkeepLabel);
            _shopSection.Add(_repairButton);
            AddOfferButtons();
            _shopSection.Add(_messageLabel);
            Add(_shopSection);
            Add(_claimSection);
        }

        public void Refresh()
        {
            bool hasHouse = _menu.HasHouse;
            bool canClaim = _menu.CanClaim;
            bool showsHint = !_firstHouse.IsActive && _menu.ShowsClaimHint && _menu.HasFocusedBuilding;
            bool canSearch = _menu.CanOrderSearch;
            HudStyle.SetVisible(parent, hasHouse || canClaim || showsHint || canSearch);
            HudStyle.SetVisible(_claimSection, canClaim || showsHint || canSearch);
            HudStyle.SetVisible(_claimHint, showsHint);
            HudStyle.SetVisible(_searchButton, canSearch);
            HudStyle.SetVisible(_claimButton, canClaim);
            HudStyle.SetVisible(_shopSection, hasHouse);
            // Built only while shown: it is set again in the same frame the hint appears.
            if (showsHint)
            {
                _claimHint.text = _menu.ClaimHintText();
            }

            if (hasHouse)
            {
                RefreshShop();
            }
        }

        private void AddOfferButtons()
        {
            for (int index = 0; index < _menu.OfferCount; index++)
            {
                int offerIndex = index;
                Button button = _style.CreateButton(_menu.OfferLabel(offerIndex), () => _messageLabel.text = _menu.Buy(offerIndex));
                _offerButtons.Add(button);
                _shopSection.Add(button);
            }
        }

        private void RefreshShop()
        {
            UpkeepMenu upkeep = _menu.Upkeep;
            _incomeLabel.text = upkeep.IncomeText();
            _healthLabel.text = _menu.HouseHealthText();
            _upkeepLabel.text = upkeep.HouseText();
            _repairButton.text = upkeep.RepairLabel();
            _repairButton.SetEnabled(upkeep.CanRepair());
            for (int index = 0; index < _offerButtons.Count; index++)
            {
                _offerButtons[index].SetEnabled(_menu.IsOfferAvailable(index));
            }
        }
    }
}

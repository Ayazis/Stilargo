using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using Stilargo.Core.Recruitment;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// The recruit offers with the soldier count: raw and trained recruits, and a row of specialist buttons, one per
    /// skill. Offers are disabled while training, broke or at the cap.
    /// </summary>
    internal sealed class RecruitPanel : VisualElement
    {
        private readonly RecruitMenu _menu;
        private readonly Label _strength;
        private readonly Label _status;
        private readonly Label _specialistHeader;
        private readonly Dictionary<Button, RecruitOrder> _offers = new Dictionary<Button, RecruitOrder>();

        public RecruitPanel(RecruitMenu menu)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            Add(HudStyle.CreateLabel(menu.Title));
            _strength = HudStyle.CreateLabel(menu.StrengthText);
            Add(_strength);
            _status = HudStyle.CreateLabel(menu.StatusText);
            Add(_status);
            foreach (RecruitOrder order in menu.TierOffers)
            {
                Add(CreateOfferButton(order));
            }

            _specialistHeader = HudStyle.CreateLabel(menu.SpecialistHeader);
            Add(_specialistHeader);
            Add(CreateSpecialistRow());
        }

        public void Refresh()
        {
            _strength.text = _menu.StrengthText;
            _status.text = _menu.StatusText;
            _specialistHeader.text = _menu.SpecialistHeader;
            foreach (KeyValuePair<Button, RecruitOrder> offer in _offers)
            {
                offer.Key.text = _menu.OfferLabel(offer.Value);
                offer.Key.SetEnabled(_menu.CanRecruit(offer.Value));
            }
        }

        private VisualElement CreateSpecialistRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            foreach (RecruitOrder order in _menu.SpecialistOffers)
            {
                row.Add(CreateOfferButton(order));
            }

            return row;
        }

        private Button CreateOfferButton(RecruitOrder order)
        {
            Button button = HudStyle.CreateButton(_menu.OfferLabel(order), () => _menu.Recruit(order));
            _offers.Add(button, order);
            return button;
        }
    }
}

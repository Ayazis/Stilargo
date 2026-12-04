using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Injuries;
using Stilargo.Core.Soldiers;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The selected soldier's name, condition and skill levels; hidden unless exactly one soldier is selected.</summary>
    internal sealed class SoldierPanel : VisualElement
    {
        private readonly SoldierCard _card;
        private readonly Label _name;
        private readonly Label _condition;
        private readonly Label _skills;
        private Soldier _shown;
        private int _shownRevision;
        private InjuryState _shownState;
        private InjurySite _shownSite;
        private readonly HudStyle _style;

        public SoldierPanel(HudStyle style, SoldierCard card)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _card = card ?? throw new ArgumentNullException(nameof(card));
            _name = _style.CreateLabel(string.Empty);
            _condition = _style.CreateLabel(string.Empty);
            _skills = _style.CreateLabel(string.Empty);
            Add(_name);
            Add(_condition);
            Add(_skills);
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            Soldier soldier = _card.Shown;
            parent.style.display = soldier == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (soldier == null)
            {
                _shown = null;
                return;
            }

            bool isNewSoldier = soldier != _shown;
            RefreshCondition(_card.ShownVitals, isNewSoldier);
            if (!isNewSoldier && soldier.Skills.LevelRevision == _shownRevision)
            {
                return;
            }

            _shown = soldier;
            _shownRevision = soldier.Skills.LevelRevision;
            _name.text = soldier.Name;
            _skills.text = HudText.SoldierSkills(soldier.Skills);
        }

        private void RefreshCondition(SoldierVitals vitals, bool isNewSoldier)
        {
            if (vitals == null)
            {
                _condition.text = string.Empty;
                return;
            }

            if (!isNewSoldier && vitals.State == _shownState && vitals.Site == _shownSite)
            {
                return;
            }

            _shownState = vitals.State;
            _shownSite = vitals.Site;
            _condition.text = HudText.Condition(vitals);
        }
    }
}

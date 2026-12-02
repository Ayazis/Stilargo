using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Soldiers;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The selected soldier's name and skill levels; hidden unless exactly one soldier is selected.</summary>
    internal sealed class SoldierPanel : VisualElement
    {
        private readonly SoldierCard _card;
        private readonly Label _name;
        private readonly Label _skills;
        private Soldier _shown;
        private int _shownRevision;

        public SoldierPanel(SoldierCard card)
        {
            _card = card ?? throw new ArgumentNullException(nameof(card));
            _name = HudStyle.CreateLabel(string.Empty);
            _skills = HudStyle.CreateLabel(string.Empty);
            Add(_name);
            Add(_skills);
        }

        /// <summary>Shows or hides the panel that holds this element, so an empty panel takes no space.</summary>
        public void Refresh()
        {
            Soldier soldier = _card.Shown;
            parent.style.display = soldier == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (soldier == null || (soldier == _shown && soldier.Skills.LevelRevision == _shownRevision))
            {
                _shown = soldier;
                return;
            }

            _shown = soldier;
            _shownRevision = soldier.Skills.LevelRevision;
            _name.text = soldier.Name;
            _skills.text = HudText.SoldierSkills(soldier.Skills);
        }
    }
}

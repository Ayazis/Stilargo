using System;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>The recruit button with the soldier count; disabled while training, broke or at the cap.</summary>
    internal sealed class RecruitPanel : VisualElement
    {
        private readonly RecruitMenu _menu;
        private readonly Label _strength;
        private readonly Button _button;

        public RecruitPanel(RecruitMenu menu)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            Add(HudStyle.CreateLabel(menu.Title));
            _strength = HudStyle.CreateLabel(menu.StrengthText);
            Add(_strength);
            _button = HudStyle.CreateButton(menu.ButtonText, () => _menu.Recruit());
            Add(_button);
        }

        public void Refresh()
        {
            _strength.text = _menu.StrengthText;
            _button.text = _menu.ButtonText;
            _button.SetEnabled(_menu.CanRecruit);
        }
    }
}

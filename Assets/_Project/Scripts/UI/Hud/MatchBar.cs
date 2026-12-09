using System;
using Stilargo.Core.Economy;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// The top bar: time left, each side's territory, the hill and the player's money on one row, and both AI plans
    /// on a second row while the player's side is under AI command.
    /// </summary>
    internal sealed class MatchBar : VisualElement
    {
        private readonly Wallet _wallet;
        private readonly IHillStatus _hillStatus;
        private readonly IMatchReport _match;
        private readonly Label _timer;
        private readonly Label _territory;
        private readonly Label _hill;
        private readonly Label _money;
        private readonly Label _plans;
        private int _shownBalance = -1;
        private int _shownSeconds = -1;

        public MatchBar(HudStyle style, HudContent content)
        {
            if (style == null)
            {
                throw new ArgumentNullException(nameof(style));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            _wallet = content.Wallet;
            _hillStatus = content.HillStatus;
            _match = content.MatchReport;
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.style.justifyContent = Justify.Center;
            _timer = AddItem(row, style.CreateLabel(string.Empty), style);
            _territory = AddItem(row, style.CreateLabel(string.Empty), style);
            _hill = AddItem(row, style.CreateLabel(string.Empty), style);
            _money = AddItem(row, style.CreateLabel(string.Empty), style);
            Add(row);
            _plans = style.CreateSmallLabel(string.Empty);
            _plans.style.unityTextAlign = TextAnchor.MiddleCenter;
            Add(_plans);
        }

        public void Refresh()
        {
            RefreshMoney();
            RefreshTimer();
            bool hasMatch = _match.IsActive;
            HudStyle.SetVisible(_territory, hasMatch);
            string plans = _match.PlanText();
            HudStyle.SetVisible(_plans, plans.Length > 0);
            if (!hasMatch)
            {
                HudStyle.SetVisible(_hill, false);
                return;
            }

            _territory.text = _match.TerritoryText();
            string hillText = _match.HillText();
            HudStyle.SetVisible(_hill, hillText.Length > 0);
            _hill.text = hillText;
            _plans.text = plans;
        }

        private static Label AddItem(VisualElement row, Label label, HudStyle style)
        {
            label.style.marginLeft = style.Settings.PanelPaddingPixels;
            label.style.marginRight = style.Settings.PanelPaddingPixels;
            row.Add(label);
            return label;
        }

        private void RefreshMoney()
        {
            int balance = _wallet.Balance;
            if (balance == _shownBalance)
            {
                return;
            }

            _shownBalance = balance;
            _money.text = HudText.Money(balance);
        }

        private void RefreshTimer()
        {
            HudStyle.SetVisible(_timer, _hillStatus.IsActive);
            if (!_hillStatus.IsActive)
            {
                return;
            }

            int wholeSeconds = Mathf.CeilToInt(_hillStatus.SecondsRemaining);
            if (wholeSeconds == _shownSeconds)
            {
                return;
            }

            _shownSeconds = wholeSeconds;
            _timer.text = HudText.MatchTimer(_hillStatus.SecondsRemaining);
        }
    }
}

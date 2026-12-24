using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Core.Injuries;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Orders;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// The one selected soldier: a portrait with the name on it, a health bar, posture with footstep noise, condition
    /// and, after the first house, skill levels.
    /// </summary>
    internal sealed class SoldierPanel : VisualElement
    {
        private const float BarHeightPixels = 6f;
        private const float LinePaddingPixels = 5f;
        private const float PercentPerWhole = 100f;
        private static readonly Color NameBackColor = new Color(0.04f, 0.07f, 0.08f, 0.86f);

        private readonly HudStyle _style;
        private readonly SoldierCard _card;
        private readonly StealthOrders _orders;
        private readonly FirstHousePhase _firstHouse;
        private readonly Label _name;
        private readonly Label _footsteps;
        private readonly Label _condition;
        private readonly Label _skills;
        private readonly VisualElement _barFill = new VisualElement { pickingMode = PickingMode.Ignore };

        public SoldierPanel(HudStyle style, SoldierCard card, StealthOrders orders, FirstHousePhase firstHouse)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _card = card ?? throw new ArgumentNullException(nameof(card));
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            _firstHouse = firstHouse ?? throw new ArgumentNullException(nameof(firstHouse));
            _name = style.CreateLabel(string.Empty);
            _footsteps = style.CreateSmallLabel(string.Empty);
            _condition = style.CreateSmallLabel(string.Empty);
            _skills = style.CreateSmallLabel(string.Empty);
            VisualElement well = style.CreateWell();
            well.style.width = style.Settings.PortraitSizePixels;
            well.Add(CreatePortrait());
            well.Add(CreateBar());
            well.Add(CreateLines());
            Add(well);
        }

        public bool HasSoldier => _card.Shown != null;

        public void Refresh()
        {
            Soldier soldier = _card.Shown;
            if (soldier == null)
            {
                return;
            }

            _name.text = soldier.Name;
            _footsteps.text = HudText.WithLight(HudText.Footsteps(CurrentPosture(), _orders.FootstepRadius), _orders.IsLightOn);
            HudStyle.SetVisible(_skills, !_firstHouse.IsActive);
            if (!_firstHouse.IsActive)
            {
                _skills.text = HudText.SoldierSkills(soldier.Skills);
            }

            RefreshCondition(_card.ShownVitals);
        }

        private Posture CurrentPosture()
        {
            if (_orders.IsActive(Posture.Prone))
            {
                return Posture.Prone;
            }

            return _orders.IsActive(Posture.Crouched) ? Posture.Crouched : Posture.Standing;
        }

        private void RefreshCondition(SoldierVitals vitals)
        {
            float fraction = vitals == null ? 0f : Mathf.Clamp01(vitals.Fraction);
            _condition.text = vitals == null ? string.Empty : HudText.Condition(vitals);
            _barFill.style.width = Length.Percent(fraction * PercentPerWhole);
        }

        // The name sits in the lower left of the picture.
        private VisualElement CreatePortrait()
        {
            var portrait = new VisualElement { pickingMode = PickingMode.Ignore };
            portrait.style.height = _style.Settings.PortraitSizePixels;
            portrait.style.backgroundImage = _style.Art.Portrait;
            portrait.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            portrait.style.justifyContent = Justify.FlexEnd;
            portrait.style.alignItems = Align.FlexStart;
            _name.style.color = HudStyle.ToColor(_style.Settings.Palette.Friendly);
            _name.style.backgroundColor = NameBackColor;
            _name.style.unityFontStyleAndWeight = FontStyle.Bold;
            HudStyle.SetPadding(_name, LinePaddingPixels);
            portrait.Add(_name);
            return portrait;
        }

        private VisualElement CreateBar()
        {
            var track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.style.height = BarHeightPixels;
            track.style.backgroundColor = Color.black;
            _barFill.style.height = BarHeightPixels;
            _barFill.style.backgroundColor = HudStyle.ToColor(_style.Settings.Palette.Friendly);
            track.Add(_barFill);
            return track;
        }

        private VisualElement CreateLines()
        {
            var lines = new VisualElement { pickingMode = PickingMode.Ignore };
            HudStyle.SetPadding(lines, LinePaddingPixels);
            VisualElement noise = HudStyle.CreateRow();
            noise.style.alignItems = Align.Center;
            HudStyle.SetPadding(_footsteps, 0f);
            HudStyle.SetPadding(_condition, 0f);
            noise.Add(_style.CreateIcon(HudIcon.Sound, _style.Settings.SmallFontSizePixels, _style.Settings.Palette.Value));
            noise.Add(_footsteps);
            lines.Add(noise);
            lines.Add(_condition);
            lines.Add(_skills);
            return lines;
        }
    }
}

using System;
using System.Numerics;
using Stilargo.Core.Hud;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// All that photo mode keeps on screen: the lighting menu docked at the right, or the small tab it folds into.
    /// While photo mode is on it stops game time.
    /// </summary>
    internal sealed class PhotoModePanel : VisualElement
    {
        private const float MaxHeightPercent = 95f;

        private readonly HudStyle _style;
        private readonly PhotoMode _photoMode;
        private readonly LightingMenu _lighting;
        private readonly TimeFreeze _freeze = new TimeFreeze();
        private readonly VisualElement _menu;
        private readonly Button _tab;
        private readonly MenuSectionsView _sections;

        /// <param name="lighting">Null when the match has no lighting to tune; the menu then only leaves photo mode.</param>
        public PhotoModePanel(HudStyle style, PhotoMode photoMode, LightingMenu lighting)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _photoMode = photoMode ?? throw new ArgumentNullException(nameof(photoMode));
            _lighting = lighting;
            DockAtRightEdge();
            _menu = _style.CreatePanel();
            _sections = new MenuSectionsView(_style);
            _tab = _style.CreateButton(PhotoMode.UnfoldMenuLabel, ToggleMenu);
            BuildMenu();
            Add(_menu);
            Add(_tab);
            _photoMode.ActiveChanged += Apply;
            Show();
        }

        /// <summary>Call every frame, with how far the pointer moved and the time since the last frame.</summary>
        public void Tick(Vector2 pointerDelta, float unscaledSeconds)
        {
            if (!_photoMode.IsActive)
            {
                return;
            }

            if (pointerDelta != Vector2.Zero)
            {
                _photoMode.WakeTab();
            }

            _photoMode.Tick(unscaledSeconds);
            HudStyle.SetVisible(_tab, _photoMode.IsTabShown);
        }

        private void DockAtRightEdge()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.right = _style.Settings.EdgeMarginPixels;
            style.top = _style.Settings.EdgeMarginPixels;
            style.bottom = _style.Settings.EdgeMarginPixels;
            style.alignItems = Align.FlexEnd;
        }

        private void BuildMenu()
        {
            _menu.style.width = _style.Settings.PauseMenuWidthPixels;
            _menu.style.maxHeight = Length.Percent(MaxHeightPercent);
            _menu.Add(_style.CreateLabel(PhotoMode.Label));
            _menu.Add(_style.CreateButton(PhotoMode.FoldMenuLabel, ToggleMenu));

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexShrink = 1f;
            _sections.ItemActivated += ShowLightingSections;
            scroll.Add(_sections);
            _menu.Add(scroll);

            _menu.Add(_style.CreateButton(PhotoMode.LeaveLabel, _photoMode.Leave));
            _menu.Add(_style.CreateSmallLabel(PhotoMode.KeyHint));
        }

        private void Apply(bool isActive)
        {
            _freeze.SetFrozen(isActive);
            if (isActive)
            {
                // The Esc menu's lighting page may have changed the look since the last visit.
                ShowLightingSections();
            }

            Show();
        }

        private void ToggleMenu()
        {
            _photoMode.ToggleMenu();
            Show();
        }

        private void Show()
        {
            HudStyle.SetVisible(this, _photoMode.IsActive);
            HudStyle.SetVisible(_menu, _photoMode.IsMenuUnfolded);
            HudStyle.SetVisible(_tab, _photoMode.IsTabShown);
        }

        // Rebuilt instead of relabelled: saving or forgetting a look changes the list of presets.
        private void ShowLightingSections()
        {
            if (_lighting != null)
            {
                _sections.Show(_lighting.CreateSections());
            }
        }
    }
}

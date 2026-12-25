using System;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// Photo mode: the HUD and the map markers leave the picture and the game stands still. Only the lighting menu stays.
    /// It folds away into a small tab, which leaves the picture too once the pointer rests.
    /// </summary>
    public sealed class PhotoMode
    {
        public const string Label = "Photo mode";
        public const string FoldMenuLabel = "Fold away";
        public const string UnfoldMenuLabel = "Lighting";
        public const string LeaveLabel = "Leave photo mode";
        public const string KeyHint = "P or Esc leaves photo mode.";

        private readonly float _tabIdleSeconds;
        private float _idleSeconds;
        private IUiPointerBlocker _menu = new NoUiPointerBlocker();

        /// <param name="tabIdleSeconds">How long the folded menu's tab stays once the pointer rests; 0 keeps it on screen.</param>
        public PhotoMode(float tabIdleSeconds)
        {
            if (!(tabIdleSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(tabIdleSeconds), tabIdleSeconds, "Must be zero or more.");
            }

            _tabIdleSeconds = tabIdleSeconds;
        }

        public event Action<bool> ActiveChanged;

        public bool IsActive { get; private set; }

        /// <summary>Kept between visits, so a folded menu stays folded the next time.</summary>
        public bool IsMenuUnfolded { get; private set; } = true;

        public bool IsTabShown => !IsMenuUnfolded && (_tabIdleSeconds == 0f || _idleSeconds < _tabIdleSeconds);

        public bool IsPointerOverMenu => _menu.IsPointerOverUi;

        public void UseMenu(IUiPointerBlocker menu)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
        }

        public void Enter()
        {
            SetActive(true);
        }

        public void Leave()
        {
            SetActive(false);
        }

        public void Toggle()
        {
            SetActive(!IsActive);
        }

        public void ToggleMenu()
        {
            IsMenuUnfolded = !IsMenuUnfolded;
            WakeTab();
        }

        /// <summary>Call when the pointer moves, so the tab comes back.</summary>
        public void WakeTab()
        {
            _idleSeconds = 0f;
        }

        public void Tick(float seconds)
        {
            _idleSeconds += seconds;
        }

        private void SetActive(bool isActive)
        {
            if (IsActive == isActive)
            {
                return;
            }

            IsActive = isActive;
            WakeTab();
            ActiveChanged?.Invoke(IsActive);
        }
    }
}

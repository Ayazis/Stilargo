using System;
using System.Globalization;
using Stilargo.Core.Economy;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The Esc menu: opens and closes, switches between the main page, settings, graphics and lighting, sets the player's money,
    /// restarts and quits. The view only shows this state and forwards clicks.
    /// </summary>
    public sealed class PauseMenu
    {
        public const string Title = "Paused";
        public const string SettingsTitle = "Settings";
        public const string ResumeLabel = "Resume";
        public const string SettingsLabel = "Settings";
        public const string GraphicsLabel = "Graphics";
        public const string LightingLabel = "Lighting";
        public const string RestartLabel = "Restart";
        public const string QuitLabel = "Quit game";
        public const string BackLabel = "Back";
        public const string MoneyFieldLabel = "Money";
        public const string ApplyMoneyLabel = "Set money";
        public const string InvalidMoneyMessage = "Enter a whole number of 0 or more.";

        private readonly Wallet _wallet;
        private readonly IGameQuitter _quitter;
        private readonly IGameRestarter _restarter;

        public PauseMenu(Wallet wallet, IGameQuitter quitter, IGameRestarter restarter)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _quitter = quitter ?? throw new ArgumentNullException(nameof(quitter));
            _restarter = restarter ?? throw new ArgumentNullException(nameof(restarter));
        }

        public event Action<bool> OpenChanged;

        public bool IsOpen { get; private set; }

        public PauseMenuPage Page { get; private set; } = PauseMenuPage.Main;

        public int CurrentMoney => _wallet.Balance;

        /// <summary>Esc closes an open page first, so the player backs out one level at a time.</summary>
        public void HandleEscape()
        {
            if (IsOpen && Page != PauseMenuPage.Main)
            {
                ShowMain();
                return;
            }

            SetOpen(!IsOpen);
        }

        public void Resume()
        {
            SetOpen(false);
        }

        public void ShowSettings()
        {
            RequireOpen();
            Page = PauseMenuPage.Settings;
        }

        public void ShowGraphics()
        {
            RequireOpen();
            Page = PauseMenuPage.Graphics;
        }

        public void ShowLighting()
        {
            RequireOpen();
            Page = PauseMenuPage.Lighting;
        }

        public void ShowMain()
        {
            RequireOpen();
            Page = PauseMenuPage.Main;
        }

        /// <summary>Sets the money from what the player typed; returns the message to show.</summary>
        public string ApplyMoney(string typedAmount)
        {
            if (!int.TryParse(typedAmount, NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount) || amount < 0)
            {
                return InvalidMoneyMessage;
            }

            _wallet.SetBalance(amount);
            return $"Money set to {amount}.";
        }

        /// <summary>Closes first, so game time runs again before the game starts over.</summary>
        public void Restart()
        {
            Resume();
            _restarter.Restart();
        }

        public void Quit()
        {
            _quitter.Quit();
        }

        private void SetOpen(bool isOpen)
        {
            Page = PauseMenuPage.Main;
            if (IsOpen == isOpen)
            {
                return;
            }

            IsOpen = isOpen;
            OpenChanged?.Invoke(IsOpen);
        }

        private void RequireOpen()
        {
            if (!IsOpen)
            {
                throw new InvalidOperationException("The pause menu is closed.");
            }
        }
    }
}

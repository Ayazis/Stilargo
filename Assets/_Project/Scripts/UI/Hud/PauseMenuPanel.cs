using System;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Full-screen Esc menu: a dimmed backdrop that swallows clicks, with the main page, the settings page, the
    /// graphics page and the lighting page.
    /// While open it stops game time, so units and timers freeze.
    /// </summary>
    internal sealed class PauseMenuPanel : VisualElement
    {
        private const float GraphicsPageMaxHeightPercent = 80f;
        private const float PanelMaxHeightPercent = 95f;

        private readonly HudStyle _style;
        private readonly PauseMenu _menu;
        private readonly GameOptions _options;
        private readonly VisualElement _cameraHints = new VisualElement();
        private Button _cameraPresetButton;
        private Button _fogButton;
        private Button _aiVsAiButton;
        private readonly VisualElement _panel;
        private readonly VisualElement _mainPage = new VisualElement();
        private readonly VisualElement _settingsPage = new VisualElement();
        private readonly ScrollView _graphicsPage = new ScrollView(ScrollViewMode.Vertical);
        private readonly ScrollView _lightingPage = new ScrollView(ScrollViewMode.Vertical);
        private MenuSectionsView _graphicsSections;
        private MenuSectionsView _lightingSections;
        private readonly TextField _moneyField = new TextField(PauseMenu.MoneyFieldLabel);
        private readonly Label _settingsMessage;
        private readonly TimeFreeze _freeze = new TimeFreeze();

        public PauseMenuPanel(HudStyle style, PauseMenu menu, GameOptions options)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _settingsMessage = _style.CreateLabel(string.Empty);
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            StyleBackdrop();
            _panel = _style.CreatePanel();
            _panel.style.width = _style.Settings.PauseMenuWidthPixels;
            _panel.style.maxHeight = Length.Percent(PanelMaxHeightPercent);
            BuildMainPage();
            BuildSettingsPage();
            BuildGraphicsPage();
            BuildLightingPage();
            _panel.Add(_mainPage);
            _panel.Add(_settingsPage);
            _panel.Add(_graphicsPage);
            _panel.Add(_lightingPage);
            Add(_panel);
            _menu.OpenChanged += _freeze.SetFrozen;
            Refresh();
        }

        public void Refresh()
        {
            style.display = _menu.IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            SetVisible(_mainPage, _menu.Page == PauseMenuPage.Main);
            SetVisible(_settingsPage, _menu.Page == PauseMenuPage.Settings);
            SetVisible(_graphicsPage, _menu.Page == PauseMenuPage.Graphics);
            SetVisible(_lightingPage, _menu.Page == PauseMenuPage.Lighting);
            PlaceOverGame();
        }

        private void StyleBackdrop()
        {
            style.position = Position.Absolute;
            style.left = 0;
            style.right = 0;
            style.top = 0;
            style.bottom = 0;
            style.justifyContent = Justify.Center;
        }

        // Graphics and lighting changes apply at once, so on those pages the game shows undimmed: the player sees each
        // change as they make it. The backdrop still swallows clicks.
        private void PlaceOverGame()
        {
            bool isLighting = _menu.Page == PauseMenuPage.Lighting;
            bool isGameShown = isLighting || _menu.Page == PauseMenuPage.Graphics;
            style.backgroundColor = isGameShown ? Color.clear : HudStyle.ToColor(_style.Settings.Palette.Backdrop);
            style.alignItems = isLighting ? Align.FlexEnd : Align.Center;
        }

        private void BuildMainPage()
        {
            _mainPage.Add(_style.CreateLabel(PauseMenu.Title));
            _mainPage.Add(_style.CreateButton(PauseMenu.ResumeLabel, _menu.Resume));
            _mainPage.Add(_style.CreateButton(PauseMenu.SettingsLabel, OpenSettings));
            if (_options.HasGraphics)
            {
                _mainPage.Add(_style.CreateButton(PauseMenu.GraphicsLabel, OpenGraphics));
            }

            if (_options.HasLighting)
            {
                _mainPage.Add(_style.CreateButton(PauseMenu.LightingLabel, OpenLighting));
            }

            if (_options.HasPhotoMode)
            {
                _mainPage.Add(_style.CreateButton(PhotoMode.Label, EnterPhotoMode));
            }

            _mainPage.Add(_style.CreateButton(PauseMenu.RestartLabel, _menu.Restart));
            _mainPage.Add(_style.CreateButton(PauseMenu.QuitLabel, _menu.Quit));
        }

        private void BuildSettingsPage()
        {
            _settingsPage.Add(_style.CreateLabel(PauseMenu.SettingsTitle));
            AddDifficulty();
            _style.StyleField(_moneyField);
            _settingsPage.Add(_moneyField);
            _settingsPage.Add(_style.CreateButton(PauseMenu.ApplyMoneyLabel, ApplyMoney));
            _settingsPage.Add(_settingsMessage);
            _fogButton = _style.CreateButton(_options.FogLabel, ToggleFog);
            _settingsPage.Add(_fogButton);
            AddAiVsAiButton();
            AddAiProfileButtons();
            AddCameraControls();
            _settingsPage.Add(_style.CreateButton(PauseMenu.BackLabel, _menu.ShowMain));
        }

        // The graphics page is taller than the screen at small resolutions, so it scrolls.
        private void BuildGraphicsPage()
        {
            if (!_options.HasGraphics)
            {
                return;
            }

            _graphicsPage.style.maxHeight = Length.Percent(GraphicsPageMaxHeightPercent);
            _graphicsPage.Add(_style.CreateLabel(GraphicsMenu.Title));
            _graphicsSections = new MenuSectionsView(_style);
            _graphicsSections.Show(_options.Graphics.Sections);
            _graphicsPage.Add(_graphicsSections);
            _graphicsPage.Add(_style.CreateButton(PauseMenu.BackLabel, _menu.ShowMain));
        }

        // Docked at the side; it scrolls when it does not fit. The camera still moves, so the player can judge the light.
        private void BuildLightingPage()
        {
            if (!_options.HasLighting)
            {
                return;
            }

            _lightingPage.Add(_style.CreateLabel(LightingMenu.Title));
            _lightingSections = new MenuSectionsView(_style);
            _lightingSections.ItemActivated += ShowLightingSections;
            _lightingPage.Add(_lightingSections);
            _lightingPage.Add(_style.CreateButton(PauseMenu.BackLabel, _menu.ShowMain));
            ShowLightingSections();
        }

        // Rebuilt instead of relabelled: saving or forgetting a look changes the list of presets.
        private void ShowLightingSections()
        {
            _lightingSections.Show(_options.Lighting.CreateSections());
        }

        private void AddCameraControls()
        {
            _settingsPage.Add(_style.CreateLabel(CameraControlHints.Title));
            _cameraPresetButton = _style.CreateButton(_options.CameraPresetLabel, NextCameraPreset);
            _settingsPage.Add(_cameraPresetButton);
            _settingsPage.Add(_cameraHints);
            ShowCameraHints();
        }

        private void NextCameraPreset()
        {
            _options.NextCameraPreset();
            _cameraPresetButton.text = _options.CameraPresetLabel;
            ShowCameraHints();
        }

        private void ShowCameraHints()
        {
            _cameraHints.Clear();
            foreach (ControlHint hint in _options.CameraHints)
            {
                _cameraHints.Add(_style.CreateLabel($"{hint.Action}: {hint.Keys}"));
            }
        }

        private void AddDifficulty()
        {
            if (!_options.HasDifficulty)
            {
                return;
            }

            Label description = _style.CreateSmallLabel(_options.DifficultyDescription);
            description.style.whiteSpace = WhiteSpace.Normal;
            AddCyclingButton(() => _options.DifficultyLabel, () =>
            {
                _options.NextDifficulty();
                description.text = _options.DifficultyDescription;
            });
            _settingsPage.Add(description);
        }

        private void AddAiVsAiButton()
        {
            if (!_options.HasAiVsAi)
            {
                return;
            }

            _aiVsAiButton = _style.CreateButton(_options.AiVsAiLabel, ToggleAiVsAi);
            _settingsPage.Add(_aiVsAiButton);
        }

        private void AddAiProfileButtons()
        {
            if (!_options.HasAiProfiles)
            {
                return;
            }

            AddCyclingButton(() => _options.RivalStyleLabel, _options.NextRivalStyle);
            AddCyclingButton(() => _options.RivalDifficultyLabel, _options.NextRivalDifficulty);
            AddCyclingButton(() => _options.PlayerAiStyleLabel, _options.NextPlayerAiStyle);
            AddCyclingButton(() => _options.PlayerAiDifficultyLabel, _options.NextPlayerAiDifficulty);
        }

        // A button that steps to the next choice on each click and shows the new one.
        private void AddCyclingButton(Func<string> label, Action next)
        {
            Button button = null;
            button = _style.CreateButton(label(), () =>
            {
                next();
                button.text = label();
            });
            _settingsPage.Add(button);
        }

        private void ToggleAiVsAi()
        {
            _options.ToggleAiVsAi();
            _aiVsAiButton.text = _options.AiVsAiLabel;
        }

        private void ToggleFog()
        {
            _options.ToggleFog();
            _fogButton.text = _options.FogLabel;
        }

        private void OpenSettings()
        {
            _menu.ShowSettings();
            _moneyField.value = _menu.CurrentMoney.ToString();
            _settingsMessage.text = string.Empty;
        }

        // Labels are refreshed on opening: a preset changes several settings, and the upscalers are detected only
        // once the pipeline renders.
        private void OpenGraphics()
        {
            _menu.ShowGraphics();
            _graphicsSections.RefreshLabels();
        }

        private void OpenLighting()
        {
            _menu.ShowLighting();
            ShowLightingSections();
        }

        // Closes the menu first, so photo mode takes the running game speed as the one to come back to.
        private void EnterPhotoMode()
        {
            _menu.Resume();
            _options.PhotoMode.Enter();
        }

        private void ApplyMoney()
        {
            _settingsMessage.text = _menu.ApplyMoney(_moneyField.value);
        }

        private static void SetVisible(VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}

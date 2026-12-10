using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Full-screen Esc menu: a dimmed backdrop that swallows clicks, with the main page, the settings page and the
    /// graphics page.
    /// While open it stops game time, so units and timers freeze.
    /// </summary>
    internal sealed class PauseMenuPanel : VisualElement
    {
        private const float PausedTimeScale = 0f;
        private const float GraphicsPageMaxHeightPercent = 80f;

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
        private readonly List<(Button Button, GraphicsMenuItem Item)> _graphicsButtons = new List<(Button Button, GraphicsMenuItem Item)>();
        private readonly List<(Slider Slider, GraphicsMenuSlider Item)> _graphicsSliders = new List<(Slider Slider, GraphicsMenuSlider Item)>();
        private readonly TextField _moneyField = new TextField(PauseMenu.MoneyFieldLabel);
        private readonly Label _settingsMessage;
        private float _timeScaleBeforePause = 1f;

        public PauseMenuPanel(HudStyle style, PauseMenu menu, GameOptions options)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _settingsMessage = _style.CreateLabel(string.Empty);
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            StyleBackdrop();
            _panel = _style.CreatePanel();
            _panel.style.width = _style.Settings.PauseMenuWidthPixels;
            BuildMainPage();
            BuildSettingsPage();
            BuildGraphicsPage();
            _panel.Add(_mainPage);
            _panel.Add(_settingsPage);
            _panel.Add(_graphicsPage);
            Add(_panel);
            _menu.OpenChanged += OnOpenChanged;
            Refresh();
        }

        public void Refresh()
        {
            style.display = _menu.IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
            SetVisible(_mainPage, _menu.Page == PauseMenuPage.Main);
            SetVisible(_settingsPage, _menu.Page == PauseMenuPage.Settings);
            SetVisible(_graphicsPage, _menu.Page == PauseMenuPage.Graphics);
            ShowGameBehindGraphicsPage(_menu.Page == PauseMenuPage.Graphics);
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

        // Graphics changes apply at once, so on the graphics page the game shows undimmed: the player sees each change
        // as they make it. The backdrop still swallows clicks.
        private void ShowGameBehindGraphicsPage(bool isGraphicsPage)
        {
            style.backgroundColor = isGraphicsPage ? Color.clear : HudStyle.ToColor(_style.Settings.Palette.Backdrop);
            style.alignItems = Align.Center;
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

            _mainPage.Add(_style.CreateButton(PauseMenu.QuitLabel, _menu.Quit));
        }

        private void BuildSettingsPage()
        {
            _settingsPage.Add(_style.CreateLabel(PauseMenu.SettingsTitle));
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
            foreach (GraphicsMenuSection section in _options.Graphics.Sections)
            {
                _graphicsPage.Add(_style.CreateSmallLabel(section.Title));
                foreach (GraphicsMenuSlider slider in section.Sliders)
                {
                    AddGraphicsSlider(slider);
                }

                foreach (GraphicsMenuItem item in section.Items)
                {
                    AddGraphicsButton(item);
                }
            }

            _graphicsPage.Add(_style.CreateButton(PauseMenu.BackLabel, _menu.ShowMain));
        }

        // Every graphics button is relabelled after a click: a preset changes several settings at once.
        private void AddGraphicsButton(GraphicsMenuItem item)
        {
            Button button = _style.CreateButton(item.Label, () =>
            {
                item.Activate();
                RefreshGraphicsLabels();
            });
            _graphicsButtons.Add((button, item));
            _graphicsPage.Add(button);
        }

        // The slider snaps to whole steps; the label follows it while dragging and the other labels follow the change.
        private void AddGraphicsSlider(GraphicsMenuSlider item)
        {
            var slider = new Slider(item.Label, 0, item.StepCount - 1) { value = item.Step };
            slider.RegisterValueChangedCallback(change =>
            {
                int step = Mathf.RoundToInt(change.newValue);
                if (step != item.Step)
                {
                    item.SetStep(step);
                }

                RefreshGraphicsLabels();
            });
            _graphicsSliders.Add((slider, item));
            _graphicsPage.Add(slider);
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
            RefreshGraphicsLabels();
        }

        private void RefreshGraphicsLabels()
        {
            foreach ((Button button, GraphicsMenuItem item) in _graphicsButtons)
            {
                button.text = item.Label;
            }

            foreach ((Slider slider, GraphicsMenuSlider item) in _graphicsSliders)
            {
                slider.SetValueWithoutNotify(item.Step);
                slider.label = item.Label;
            }
        }

        private void ApplyMoney()
        {
            _settingsMessage.text = _menu.ApplyMoney(_moneyField.value);
        }

        private void OnOpenChanged(bool isOpen)
        {
            if (isOpen)
            {
                _timeScaleBeforePause = Time.timeScale;
                Time.timeScale = PausedTimeScale;
                return;
            }

            Time.timeScale = _timeScaleBeforePause;
        }

        private static void SetVisible(VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}

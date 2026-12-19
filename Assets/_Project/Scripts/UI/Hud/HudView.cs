using System;
using System.Collections.Generic;
using Stilargo.Core.Audio;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Hud;
using Stilargo.Core.Input;
using Stilargo.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// The player's HUD, built in code with UI Toolkit. A top bar holds the timer, territory, hill and money; the left
    /// column the selected soldier, stance and carry buttons, with the marker legend at the bottom; the right column the
    /// focused building, fortify and training, with recruiting at the bottom. The match result shows in the middle and
    /// Esc opens the pause menu. Sizes and colours come from <c>Hud.json</c>. It only reads Core state and forwards
    /// button clicks to Core menus.
    /// </summary>
    public sealed class HudView : MonoBehaviour, IUiPointerBlocker
    {
        [SerializeField] private PanelSettings _panelSettings;

        private readonly List<Action> _panelRefreshes = new List<Action>();
        private IPlayerInput _input;
        private HudContent _content;
        private Gameplay.Orders.StealthOrders _stealth;

        private GearMenu _gear;

        public void UseStealthOrders(Gameplay.Orders.StealthOrders orders, GearMenu gear)
        {
            _stealth = orders ?? throw new ArgumentNullException(nameof(orders));
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
        }

        private HudStyle _style;
        private VisualElement _root;
        private LevelUpPanel _levelUpPanel;
        private ResultOverlay _resultOverlay;
        private PauseMenu _pauseMenu;
        private PauseMenuPanel _pauseMenuPanel;
        private HealthBarOverlay _healthBars;
        private RoomSearchPanel _roomSearch;
        private DoorPanel _doors;
        private Camera _doorCamera;
        private Camera _roomCamera;
        private float _secondsSinceRefresh = float.PositiveInfinity;

        public bool IsPointerOverUi
        {
            get
            {
                if (_root == null)
                {
                    return false;
                }

                System.Numerics.Vector2 pointer = _input.PointerScreenPosition;
                var screenPoint = new Vector2(pointer.X, Screen.height - pointer.Y);
                Vector2 panelPoint = RuntimePanelUtils.ScreenToPanel(_root.panel, screenPoint);
                return _root.panel.Pick(panelPoint) != null;
            }
        }

        public void Construct(HudContent content, IPlayerInput input, PauseMenu pauseMenu)
        {
            if (_root != null)
            {
                throw new InvalidOperationException($"{nameof(HudView)} is already constructed.");
            }

            _content = content ?? throw new ArgumentNullException(nameof(content));
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _pauseMenu = pauseMenu ?? throw new ArgumentNullException(nameof(pauseMenu));
            _style = new HudStyle(content.Settings);
            _root = CreateRoot();
            BuildWidgets();
        }

        /// <summary>Draws a health bar over every unit in <paramref name="sources"/>. Call once, after <see cref="Construct"/>.</summary>
        public void ShowHealthBars(IReadOnlyList<HealthBarSource> sources, UnityEngine.Camera camera)
        {
            if (_root == null)
            {
                throw new InvalidOperationException($"Construct {nameof(HudView)} before showing health bars.");
            }

            if (_healthBars != null)
            {
                throw new InvalidOperationException($"{nameof(HudView)} already shows health bars.");
            }

            // Inserted first so every panel draws on top of the bars.
            _healthBars = new HealthBarOverlay(sources, camera);
            _root.Insert(0, _healthBars);
        }

        public void ShowRoomSearch(Camera camera, StartHouseLook look)
        {
            _roomCamera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _roomSearch = new RoomSearchPanel(_style, _content.RoomSearchMenu, look);
            _root.Insert(0, _roomSearch);
            _panelRefreshes.Add(_roomSearch.Refresh);
        }

        public void ShowDoors(Camera camera)
        {
            _doorCamera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _doors = new DoorPanel(_style, _content.DoorMenu);
            _root.Insert(0, _doors);
            _panelRefreshes.Add(_doors.Refresh);
        }

        /// <summary>Every HUD button, pause menu included, ticks when clicked. Call once, after <see cref="Construct"/>.</summary>
        public void UseClickSound(ISoundPlayer sounds)
        {
            if (_root == null)
            {
                throw new InvalidOperationException($"Construct {nameof(HudView)} before giving it sounds.");
            }

            if (sounds == null)
            {
                throw new ArgumentNullException(nameof(sounds));
            }

            _root.RegisterCallback<ClickEvent>(click =>
            {
                if (click.target is Button)
                {
                    sounds.Play(SoundCue.UiClick);
                }
            });
        }

        private void Update()
        {
            if (_root == null)
            {
                return;
            }

            if (_input.WasPauseMenuPressedThisFrame)
            {
                _pauseMenu.HandleEscape();
            }

            _pauseMenuPanel.Refresh();
            if (_healthBars != null)
            {
                _healthBars.Refresh();
            }

            RefreshPanelsWhenDue();
        }

        private void LateUpdate()
        {
            _roomSearch?.Place(_roomCamera);
            _doors?.Place(_doorCamera);
        }

        // Panel text only changes a few times a second, so it refreshes at the interval from Hud.json.
        private void RefreshPanelsWhenDue()
        {
            _secondsSinceRefresh += Time.deltaTime;
            if (_secondsSinceRefresh < _content.Settings.RefreshIntervalSeconds)
            {
                return;
            }

            float elapsedSeconds = float.IsPositiveInfinity(_secondsSinceRefresh) ? 0f : _secondsSinceRefresh;
            _secondsSinceRefresh = 0f;
            foreach (Action refresh in _panelRefreshes)
            {
                refresh();
            }

            if (_levelUpPanel != null)
            {
                _levelUpPanel.Refresh(elapsedSeconds);
            }

            _resultOverlay.Refresh();
        }

        private VisualElement CreateRoot()
        {
            if (_panelSettings == null)
            {
                throw new InvalidOperationException($"{nameof(HudView)} on '{name}' has no PanelSettings assigned.");
            }

            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            if (document.rootVisualElement == null)
            {
                throw new InvalidOperationException($"{nameof(HudView)} on '{name}' got no UI root from its UIDocument.");
            }

            return document.rootVisualElement;
        }

        private void BuildWidgets()
        {
            if (_content.Options == null)
            {
                throw new InvalidOperationException($"{nameof(HudView)} needs the play options in its content.");
            }

            VisualElement frame = CreateFrame();
            var matchBar = new MatchBar(_style, _content);
            AddPanel(frame, matchBar, matchBar.Refresh).style.alignSelf = Align.Center;
            var body = CreateBox(FlexDirection.Row);
            body.style.flexGrow = 1f;
            body.style.justifyContent = Justify.SpaceBetween;
            body.Add(BuildLeftColumn());
            body.Add(BuildRightColumn());
            frame.Add(body);
            _root.Add(frame);

            _resultOverlay = new ResultOverlay(_style, _content.MatchReport);
            _root.Add(_resultOverlay);
            _pauseMenuPanel = new PauseMenuPanel(_style, _pauseMenu, _content.Options);
            _root.Add(_pauseMenuPanel);
        }

        private VisualElement BuildLeftColumn()
        {
            VisualElement column = CreateColumn(_content.Settings.LeftColumnWidthPixels);
            VisualElement top = CreateBox(FlexDirection.Column);
            if (_content.SoldierCard != null)
            {
                var soldierPanel = new SoldierPanel(_style, _content.SoldierCard);
                AddPanel(top, soldierPanel, soldierPanel.Refresh);
            }

            if (_content.LevelUpNotices != null)
            {
                _levelUpPanel = new LevelUpPanel(_style, _content.LevelUpNotices);
                AddPanel(top, _levelUpPanel, null);
            }

            if (_content.CarryMenu != null)
            {
                var carryPanel = new CarryPanel(_style, _content.CarryMenu);
                AddPanel(top, carryPanel, carryPanel.Refresh);
            }

            var stanceBar = new StanceBar(_style, _content.StanceMenu);
            AddPanel(top, stanceBar, stanceBar.Refresh);
            if (_stealth != null)
            {
                var stealth = new StealthBar(_style, _stealth);
                AddPanel(top, stealth, stealth.Refresh);
            }
            column.Add(top);
            AddPanel(column, new MarkerLegend(_style), null);
            return column;
        }

        private VisualElement BuildRightColumn()
        {
            VisualElement column = CreateColumn(_content.Settings.RightColumnWidthPixels);
            VisualElement top = CreateBox(FlexDirection.Column);
            if (_gear != null)
            {
                var gear = new GearPanel(_style, _gear, _stealth);
                AddPanel(top, gear, gear.Refresh);
            }

            if (_content.BuildingReport != null)
            {
                var buildingPanel = new BuildingPanel(_style, _content.FortifyMenu, _content.BuildingReport);
                AddPanel(top, buildingPanel, buildingPanel.Refresh);
            }

            var fortifyPanel = new FortifyPanel(_style, _content.FortifyMenu);
            AddPanel(top, fortifyPanel, fortifyPanel.Refresh);
            if (_content.TrainingMenu != null)
            {
                var trainingPanel = new TrainingPanel(_style, _content.TrainingMenu);
                AddPanel(top, trainingPanel, trainingPanel.Refresh);
            }

            column.Add(top);
            if (_content.RecruitMenu != null)
            {
                var recruitPanel = new RecruitPanel(_style, _content.RecruitMenu);
                AddPanel(column, recruitPanel, recruitPanel.Refresh);
            }

            return column;
        }

        // Fills the screen inside the edge margin; the top bar sits above the two columns, so nothing overlaps.
        private VisualElement CreateFrame()
        {
            VisualElement frame = CreateBox(FlexDirection.Column);
            float margin = _content.Settings.EdgeMarginPixels;
            frame.style.position = Position.Absolute;
            frame.style.left = margin;
            frame.style.right = margin;
            frame.style.top = margin;
            frame.style.bottom = margin;
            return frame;
        }

        // Its first child sits at the top and its last at the bottom of the screen.
        private static VisualElement CreateColumn(float widthPixels)
        {
            VisualElement column = CreateBox(FlexDirection.Column);
            column.style.width = widthPixels;
            column.style.justifyContent = Justify.SpaceBetween;
            return column;
        }

        private static VisualElement CreateBox(FlexDirection direction)
        {
            var box = new VisualElement();
            box.pickingMode = PickingMode.Ignore;
            box.style.flexDirection = direction;
            return box;
        }

        private VisualElement AddPanel(VisualElement parent, VisualElement content, Action refresh)
        {
            VisualElement panel = _style.CreatePanel();
            panel.Add(content);
            parent.Add(panel);
            if (refresh != null)
            {
                _panelRefreshes.Add(refresh);
            }

            return panel;
        }
    }
}

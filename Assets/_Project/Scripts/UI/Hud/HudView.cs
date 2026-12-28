using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Audio;
using Stilargo.Core.Hud;
using Stilargo.Core.Input;
using Stilargo.Core.Performance;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Mutants;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// The player's HUD, built in code with UI Toolkit in the Frontline style. A top bar holds the timer, territory, hill
    /// and money. The selected soldier's portrait and supplies fill the lower left corner and the command tray the lower
    /// right, with alerts above it. Notices, carrying and the legend sit on the left; the focused building, handing over
    /// gear, fortify, training and recruiting on the right. The match result and a found knife show in the middle and
    /// Esc opens the pause menu. Sizes and colours come from <c>Hud.json</c>. It only reads Core state and forwards
    /// button clicks to Core menus. Until the first house is left, everything about the town stays hidden. Photo mode
    /// hides all of it but its own lighting menu.
    /// </summary>
    public sealed class HudView : MonoBehaviour, IUiPointerBlocker
    {
        private const string TakedownHint = "Takedown";
        private const float TrayCornerRadiusPixels = 24f;

        [SerializeField] private PanelSettings _panelSettings;

        private readonly List<Action> _panelRefreshes = new List<Action>();
        private readonly List<VisualElement> _townPanels = new List<VisualElement>();
        private IPlayerInput _input;
        private HudContent _content;
        private Gameplay.Orders.StealthOrders _stealth;

        private GearMenu _gear;

        public void UseStealthOrders(Gameplay.Orders.StealthOrders orders, GearMenu gear)
        {
            _stealth = orders ?? throw new ArgumentNullException(nameof(orders));
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
        }

        /// <summary>Tells a selected group's formation above the command tray. Call before <see cref="Construct"/>.</summary>
        public void UseFormationLabel(Gameplay.Orders.FormationLabelView formation)
        {
            _formation = formation != null ? formation : throw new ArgumentNullException(nameof(formation));
        }

        private Gameplay.Orders.FormationLabelView _formation;
        private HudStyle _style;
        private VisualElement _root;
        private VisualElement _hud;
        private PhotoMode _photoMode;
        private PhotoModePanel _photoModePanel;
        private LevelUpPanel _levelUpPanel;
        private ResultOverlay _resultOverlay;
        private PauseMenu _pauseMenu;
        private PauseMenuPanel _pauseMenuPanel;
        private HealthBarOverlay _healthBars;
        private MutantAlertOverlay _mutantAlerts;
        private FrameRateReadout _frameRate;
        private CompassDial _compass;
        private VisualElement _leftTop;
        private VisualElement _rightTop;
        private InteractionHint _hint;
        private HouseInteractions _interactions;
        private Camera _camera;
        private float _secondsSinceRefresh = float.PositiveInfinity;

        public bool IsPointerOverUi
        {
            get
            {
                if (_root == null)
                {
                    return false;
                }

                return _root.panel.Pick(PointerOnPanel) != null;
            }
        }

        private Vector2 PointerOnPanel
        {
            get
            {
                System.Numerics.Vector2 pointer = _input.PointerScreenPosition;
                var screenPoint = new Vector2(pointer.X, Screen.height - pointer.Y);
                return RuntimePanelUtils.ScreenToPanel(_root.panel, screenPoint);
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
            _style = new HudStyle(content.Settings, new HudArt());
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
            _healthBars = new HealthBarOverlay(_style, sources, camera);
            _hud.Insert(0, _healthBars);
        }

        /// <summary>Floats an alert icon over every mutant in <paramref name="sources"/> that is not calm. Call once, after <see cref="Construct"/>.</summary>
        public void ShowMutantAlerts(IReadOnlyList<MutantAlertSource> sources, UnityEngine.Camera camera)
        {
            if (_root == null)
            {
                throw new InvalidOperationException($"Construct {nameof(HudView)} before showing mutant alerts.");
            }

            if (_mutantAlerts != null)
            {
                throw new InvalidOperationException($"{nameof(HudView)} already shows mutant alerts.");
            }

            _mutantAlerts = new MutantAlertOverlay(_style, sources, camera);
            _hud.Insert(1, _mutantAlerts);
        }

        /// <summary>Shows the frame rate in the upper left corner. Call once, after <see cref="Construct"/>.</summary>
        public void ShowFrameRate(FrameRateMeter meter)
        {
            if (_root == null)
            {
                throw new InvalidOperationException($"Construct {nameof(HudView)} before showing the frame rate.");
            }

            _frameRate = new FrameRateReadout(_style, meter);
            _leftTop.Insert(0, _frameRate);
        }

        /// <summary>Shows the compass in the upper right corner. Call once, after <see cref="Construct"/>.</summary>
        /// <param name="cameraYawDegrees">The way the camera looks: 0 is north, 90 is east.</param>
        public void ShowCompass(Func<float> cameraYawDegrees)
        {
            if (_root == null)
            {
                throw new InvalidOperationException($"Construct {nameof(HudView)} before showing the compass.");
            }

            _compass = new CompassDial(_style, cameraYawDegrees);
            _rightTop.Insert(0, _compass);
        }

        /// <summary>Adds doors and containers to the pointer hints. Call once, after <see cref="ShowPointerHints"/>.</summary>
        public void ShowInteractions(HouseInteractions interactions, Camera camera)
        {
            _interactions = interactions ?? throw new ArgumentNullException(nameof(interactions));
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
        }

        /// <summary>Tells next to the pointer what a click does. Call once, after <see cref="UseStealthOrders"/> and <see cref="Construct"/>.</summary>
        public void ShowPointerHints(Camera camera)
        {
            if (_root == null || _stealth == null)
            {
                throw new InvalidOperationException($"Construct {nameof(HudView)} with stealth orders before showing pointer hints.");
            }

            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _hint = new InteractionHint(_style);
            _hud.Insert(0, _hint);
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
                HandleEscape();
            }

            if (_photoModePanel != null)
            {
                UpdatePhotoMode();
            }

            _pauseMenuPanel.Refresh();
            if (_healthBars != null)
            {
                _healthBars.Refresh();
            }

            if (_mutantAlerts != null)
            {
                _mutantAlerts.Refresh();
            }

            if (_frameRate != null)
            {
                _frameRate.Tick();
            }

            if (_compass != null)
            {
                _compass.Refresh();
            }

            RefreshPanelsWhenDue();
        }

        private void UpdatePhotoMode()
        {
            if (_input.WasPhotoModePressedThisFrame && !_pauseMenu.IsOpen)
            {
                _photoMode.Toggle();
            }

            _photoModePanel.Tick(_input.PointerDelta, Time.unscaledDeltaTime);
        }

        // An open popup already stops the game, so Esc closes it before it can open the pause menu.
        private void HandleEscape()
        {
            if (_photoMode != null && _photoMode.IsActive)
            {
                _photoMode.Leave();
                return;
            }

            ImportantFindNotice open = _content.ImportantFinds.FirstOrDefault(notice => notice.IsOpen);
            if (open != null)
            {
                open.Dismiss();
                return;
            }

            _pauseMenu.HandleEscape();
        }

        private void LateUpdate()
        {
            if (_hint == null)
            {
                return;
            }

            if (IsTakedownUnderPointer())
            {
                _hint.ShowClick(TakedownHint, PointerOnPanel);
                return;
            }

            InteractionSpot hovered = _interactions?.Hovered;
            if (hovered == null || !hovered.Interaction.IsAvailable)
            {
                _hint.Hide();
                return;
            }

            _hint.Show(hovered.Interaction, PointerOnPanel, _camera);
        }

        private bool IsTakedownUnderPointer()
        {
            if (IsPointerOverUi)
            {
                return false;
            }

            System.Numerics.Vector2 pointer = _input.PointerScreenPosition;
            return _stealth.TakedownCandidate(_camera.ScreenPointToRay(new Vector3(pointer.X, pointer.Y, 0f))) != null;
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
            RefreshTownPanels();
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

        private void RefreshTownPanels()
        {
            _content.FirstHouse.Tick();
            foreach (VisualElement panel in _townPanels)
            {
                HudStyle.SetVisible(panel, !_content.FirstHouse.IsActive);
            }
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

            _hud = CreateScreenLayer();
            _root.Add(_hud);
            VisualElement frame = CreateFrame();
            var matchBar = new MatchBar(_style, _content);
            AddTownPanel(frame, matchBar, matchBar.Refresh).style.alignSelf = Align.Center;
            if (_content.GoalLine != null)
            {
                var goal = new GoalPanel(_style, _content.GoalLine);
                AddPanel(frame, goal, goal.Refresh).style.alignSelf = Align.Center;
            }

            var body = CreateBox(FlexDirection.Row);
            body.style.flexGrow = 1f;
            body.style.justifyContent = Justify.SpaceBetween;
            body.Add(BuildLeftColumn());
            body.Add(BuildRightColumn());
            frame.Add(body);
            _hud.Add(frame);
            AddRoomSearch();
            AddScavengerTalk();
            AddNotes();

            _resultOverlay = new ResultOverlay(_style, _content.MatchReport);
            _hud.Add(_resultOverlay);
            foreach (ImportantFindNotice notice in _content.ImportantFinds)
            {
                _hud.Add(new ImportantFindPopup(_style, notice));
            }

            _pauseMenuPanel = new PauseMenuPanel(_style, _pauseMenu, _content.Options);
            _root.Add(_pauseMenuPanel);
            AddPhotoMode();
        }

        private void AddPhotoMode()
        {
            if (!_content.Options.HasPhotoMode)
            {
                return;
            }

            _photoMode = _content.Options.PhotoMode;
            _photoMode.UseMenu(this);
            _photoModePanel = new PhotoModePanel(_style, _photoMode, _content.Options.Lighting);
            _root.Add(_photoModePanel);
            _photoMode.ActiveChanged += ShowHudOutsidePhotoMode;
        }

        private void ShowHudOutsidePhotoMode(bool isPhotoModeOn)
        {
            HudStyle.SetVisible(_hud, !isPhotoModeOn);
        }

        // Covers the whole screen and lets the pointer through, so its children sit as they would on the root.
        private static VisualElement CreateScreenLayer()
        {
            VisualElement layer = CreateBox(FlexDirection.Column);
            layer.style.position = Position.Absolute;
            layer.style.left = 0;
            layer.style.right = 0;
            layer.style.top = 0;
            layer.style.bottom = 0;
            return layer;
        }

        // How to fight is only a choice once there is something to shoot with, or a town to fight over.
        private bool HasUseForStances => !_content.FirstHouse.IsActive || (_gear != null && _gear.SquadGear.Any(gear => gear.HasFirearm));

        private void AddRoomSearch()
        {
            if (_content.RoomSearchMenu == null)
            {
                return;
            }

            VisualElement anchor = CreateBox(FlexDirection.Row);
            anchor.style.position = Position.Absolute;
            anchor.style.left = 0;
            anchor.style.right = 0;
            anchor.style.bottom = _content.Settings.EdgeMarginPixels;
            anchor.style.justifyContent = Justify.Center;
            _hud.Add(anchor);
            var roomSearch = new RoomSearchPanel(_style, _content.RoomSearchMenu, _content.FindNotices);
            AddPanel(anchor, roomSearch, roomSearch.Refresh);
        }

        // Low in the middle, above where searches report their finds, so the two people stay in view.
        private void AddNotes()
        {
            if (_content.Notes != null)
            {
                var notes = new NotePanel(_style, _content.Notes);
                AddPanel(CreateLowerMiddle(), notes, notes.Refresh);
            }
        }

        private void AddScavengerTalk()
        {
            if (_content.ScavengerTalk == null)
            {
                return;
            }

            var talk = new ScavengerTalkPanel(_style, _content.ScavengerTalk);
            AddPanel(CreateLowerMiddle(), talk, talk.Refresh);
        }

        private VisualElement CreateLowerMiddle()
        {
            const float ShareOfScreenBelow = 22f;
            VisualElement anchor = CreateBox(FlexDirection.Row);
            anchor.style.position = Position.Absolute;
            anchor.style.left = 0;
            anchor.style.right = 0;
            anchor.style.bottom = Length.Percent(ShareOfScreenBelow);
            anchor.style.justifyContent = Justify.Center;
            _hud.Add(anchor);
            return anchor;
        }

        private VisualElement BuildLeftColumn()
        {
            VisualElement column = CreateColumn(_content.Settings.LeftColumnWidthPixels);
            VisualElement top = CreateBox(FlexDirection.Column);
            _leftTop = top;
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

            column.Add(top);
            column.Add(BuildLeftBottom());
            return column;
        }

        // The soldier fills the lower left corner, below the marker legend.
        private VisualElement BuildLeftBottom()
        {
            VisualElement bottom = CreateBox(FlexDirection.Column);
            bottom.style.alignItems = Align.FlexStart;
            AddTownPanel(bottom, new MarkerLegend(_style), null);
            if (_content.SoldierCard != null && _stealth != null)
            {
                var cluster = new SoldierCluster(
                    new SupplyReadouts(_style, _gear, _content.FirstHouse),
                    new SoldierPanel(_style, _content.SoldierCard, _stealth, _content.FirstHouse));
                VisualElement panel = AddPanel(bottom, cluster, cluster.Refresh);
                panel.style.marginLeft = -_content.Settings.EdgeMarginPixels;
                DropToScreenEdge(panel);
            }

            return bottom;
        }

        private VisualElement BuildRightBottom()
        {
            VisualElement bottom = CreateBox(FlexDirection.Column);
            if (_content.RecruitMenu != null)
            {
                var recruitPanel = new RecruitPanel(_style, _content.RecruitMenu);
                AddTownPanel(bottom, recruitPanel, recruitPanel.Refresh);
            }

            if (_stealth != null)
            {
                var alerts = new AlertReadouts(_style, _stealth, _gear, _content.FirstHouse);
                if (_formation != null)
                {
                    alerts.UseFormationLabel(_formation);
                }

                bottom.Add(alerts);
                _panelRefreshes.Add(alerts.Refresh);
            }

            var tray = new CommandTray(CreateCommandRows());
            VisualElement panel = AddPanel(bottom, tray, tray.Refresh);
            panel.style.marginRight = -_content.Settings.EdgeMarginPixels;
            panel.style.borderTopLeftRadius = TrayCornerRadiusPixels;
            DropToScreenEdge(panel);
            return bottom;
        }

        private List<CommandRow> CreateCommandRows()
        {
            var rows = new List<CommandRow>();
            if (_stealth != null)
            {
                rows.Add(new WeaponCommands(_style, _gear, _stealth, _content.FirstHouse));
                rows.Add(new PostureCommands(_style, _stealth));
                rows.Add(new LightCommands(_style, _stealth));
                rows.Add(new SupplyCommands(_style, _gear, _stealth, _content.FirstHouse));
            }

            rows.Add(new StanceCommands(_style, _content.StanceMenu, () => HasUseForStances));
            return rows;
        }

        // Cancels the frame's margin, so the corner panels grow out of the bottom of the screen.
        private void DropToScreenEdge(VisualElement panel)
        {
            panel.style.marginBottom = -_content.Settings.EdgeMarginPixels;
        }

        private VisualElement BuildRightColumn()
        {
            VisualElement column = CreateColumn(_content.Settings.RightColumnWidthPixels);
            VisualElement top = CreateBox(FlexDirection.Column);
            _rightTop = top;
            if (_gear != null)
            {
                var handoff = new HandoffPanel(_style, _gear);
                AddPanel(top, handoff, handoff.Refresh);
            }

            if (_content.BuildingReport != null)
            {
                var buildingPanel = new BuildingPanel(_style, _content.FortifyMenu, _content.BuildingReport);
                AddTownPanel(top, buildingPanel, buildingPanel.Refresh);
            }

            var fortifyPanel = new FortifyPanel(_style, _content.FortifyMenu, _content.FirstHouse);
            AddPanel(top, fortifyPanel, fortifyPanel.Refresh);
            if (_content.TrainingMenu != null)
            {
                var trainingPanel = new TrainingPanel(_style, _content.TrainingMenu);
                AddTownPanel(top, trainingPanel, trainingPanel.Refresh);
            }

            column.Add(top);
            column.Add(BuildRightBottom());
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

        // Panels show and hide themselves, so the phase switches a wrapper around them instead.
        private VisualElement AddTownPanel(VisualElement parent, VisualElement content, Action refresh)
        {
            VisualElement wrapper = CreateBox(FlexDirection.Column);
            parent.Add(wrapper);
            _townPanels.Add(wrapper);
            return AddPanel(wrapper, content, refresh);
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

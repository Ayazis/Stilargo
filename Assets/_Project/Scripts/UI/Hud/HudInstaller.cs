using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hud;
using Stilargo.Core.Performance;
using Stilargo.Gameplay.Audio;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fortification;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Wires the HUD to the services the other installers made. List it last. Step 10 calls
    /// <see cref="UseHillStatus"/> and <see cref="UseMatchReport"/> before this installer runs to fill the top bar.
    /// </summary>
    public sealed class HudInstaller : Installer
    {
        [SerializeField] private WorldInstaller _world;
        [SerializeField] private CombatInstaller _combat;
        [SerializeField] private FortificationInstaller _fortification;
        [SerializeField] private HudView _view;
        [SerializeField] private AudioInstaller _audio;

        private IHillStatus _hillStatus = new NoHillStatus();
        private IMatchReport _matchReport = new NoMatchReport();
        private IGoalLine _goalLine;
        private ScavengerTalk _scavengerTalk;
        private IAiVsAiToggle _aiVsAi;
        private IAiProfileToggle _rivalAi;
        private IAiProfileToggle _playerAi;

        public void UseHillStatus(IHillStatus hillStatus)
        {
            _hillStatus = hillStatus ?? throw new ArgumentNullException(nameof(hillStatus));
        }

        /// <summary>Fills the top bar with territory, hill and plans, and shows the result; without it those lines stay hidden.</summary>
        public void UseMatchReport(IMatchReport matchReport)
        {
            _matchReport = matchReport ?? throw new ArgumentNullException(nameof(matchReport));
        }

        /// <summary>Shows a scenario's goal at the top of the screen; without it there is no such line.</summary>
        public void UseGoalLine(IGoalLine goalLine)
        {
            _goalLine = goalLine ?? throw new ArgumentNullException(nameof(goalLine));
        }

        /// <summary>Shows the talk with a scenario's scavenger while a soldier stands close to them.</summary>
        public void UseScavengerTalk(ScavengerTalk talk)
        {
            _scavengerTalk = talk ?? throw new ArgumentNullException(nameof(talk));
        }

        /// <summary>Puts the AI-versus-AI switch on the settings page; without it the page has no such button.</summary>
        public void UseAiVsAi(IAiVsAiToggle aiVsAi)
        {
            _aiVsAi = aiVsAi ?? throw new ArgumentNullException(nameof(aiVsAi));
        }

        /// <summary>Puts each AI's style and difficulty on the settings page; without them the page has no such buttons.</summary>
        public void UseAiProfiles(IAiProfileToggle rivalAi, IAiProfileToggle playerAi)
        {
            _rivalAi = rivalAi ?? throw new ArgumentNullException(nameof(rivalAi));
            _playerAi = playerAi ?? throw new ArgumentNullException(nameof(playerAi));
        }

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ValidateReferences();
            var stanceMenu = new StanceMenu(_combat.SelectionController.Selection, _combat.SelectionStance);
            HudContent content = new HudContent(_world.Wallet, stanceMenu, _fortification.FortifyMenu)
                .WithSettings(context.Config.Hud)
                .WithHillStatus(_hillStatus)
                .WithMatchReport(_matchReport)
                .WithBuildingReport(_fortification.BuildingReport)
                .WithRecruitMenu(new RecruitMenu(_fortification.PlayerBarracks))
                .WithTrainingMenu(_fortification.TrainingMenu)
                .WithSoldierCard(new SoldierCard(_combat.SelectionController.Selection, _combat.SoldierByUnit, _combat.VitalsByUnit))
                .WithCarryMenu(new CarryMenu(_combat.SelectionController.Selection, _combat.CarrierByUnit))
                .WithLevelUpNotices(new LevelUpNotices(_combat.SkillProgression, Team.Blue, context.Config.Experience))
                .WithOptions(CreateOptions(context));
            if (_combat.HouseInteractions != null)
            {
                content = content.WithRoomSearch(_combat.RoomSearchMenu)
                    .WithFindNotices(new FindNotices(_combat.HouseSearch, context.Config.Hud))
                    .WithImportantFinds(_combat.ImportantFinds)
                    .WithNotes(new NoteReader(_combat.HouseSearch));
                if (context.Config.Pharmacy.IsEnabled || context.Config.Hud.HidesTownInFirstHouse)
                {
                    content = content.WithFirstHouse(CreateFirstHousePhase(context.Config.Pharmacy.IsEnabled));
                }
            }

            if (_goalLine != null)
            {
                content = content.WithGoalLine(_goalLine);
            }

            if (_scavengerTalk != null)
            {
                content = content.WithScavengerTalk(_scavengerTalk);
            }

            var pauseMenu = new PauseMenu(_world.Wallet, new ApplicationQuitter(), new SceneRestarter());
            _view.UseStealthOrders(_combat.StealthOrders, _combat.GearMenu);
            _view.UseFormationLabel(_combat.FormationLabel);
            _view.Construct(content, context.PlayerInput, pauseMenu);
            _view.ShowHealthBars(_combat.HealthBars, _combat.Camera);
            _view.ShowMutantAlerts(_combat.MutantAlerts, _combat.Camera);
            _view.ShowPointerHints(_combat.Camera);
            _view.ShowCompass(() => _combat.CameraRig.FlatFacing.eulerAngles.y);
            if (_combat.HouseInteractions != null)
            {
                _view.ShowInteractions(_combat.HouseInteractions, _combat.Camera);
            }

            _view.UseClickSound(_audio.Sounds);
            _combat.SelectionController.UseUiPointerBlocker(_view);
            ShowFrameRate(context.Config.Performance);
            if (context.PhotoMode != null)
            {
                HideMarkersIn(context.PhotoMode);
            }
        }

        private void HideMarkersIn(PhotoMode photoMode)
        {
            var displays = new List<IMarkerDisplay>
            {
                new CameraMarkerLayer(_combat.Camera),
                _combat.SoundWaves,
                _fortification.Highlighter
            };
            if (_combat.SightCones != null)
            {
                displays.Add(_combat.SightCones);
            }

            gameObject.AddComponent<PhotoModeMarkers>().Construct(photoMode, displays);
        }

        // A scenario plays in the town but not for it, so there the phase never ends.
        private FirstHousePhase CreateFirstHousePhase(bool isScenario)
        {
            if (isScenario)
            {
                return new FirstHousePhase(() => true, () => false);
            }

            return new FirstHousePhase(
                () => _combat.LivePlayerUnits.All(soldier => _combat.IsInStartHouse(soldier.Position.ToUnity())),
                () => _fortification.FortifyMenu.IsClaimed);
        }

        private void ShowFrameRate(PerformanceSettings settings)
        {
            if (!settings.IsFrameRateShown)
            {
                return;
            }

            _view.ShowFrameRate(new FrameRateMeter(settings));
        }

        private GameOptions CreateOptions(GameContext context)
        {
            var options = new GameOptions(context.CameraControls, _world.VisibilityGrid);
            if (context.Config.Difficulty != null)
            {
                options.WithDifficulty(context.Config.Difficulty);
            }

            if (context.Graphics != null)
            {
                options.WithGraphics(new GraphicsMenu(context.Graphics));
            }

            if (context.Lighting != null)
            {
                options.WithLighting(new LightingMenu(context.Lighting));
            }

            if (context.PhotoMode != null)
            {
                options.WithPhotoMode(context.PhotoMode);
            }

            if (_aiVsAi != null)
            {
                options.WithAiVsAi(_aiVsAi);
            }

            if (_rivalAi != null)
            {
                options.WithAiProfiles(_rivalAi, _playerAi);
            }

            return options;
        }

        private void ValidateReferences()
        {
            if (_world == null || _combat == null || _fortification == null || _view == null || _audio == null)
            {
                throw new InvalidOperationException($"{nameof(HudInstaller)} on '{name}' needs the world, combat and fortification installers and a HudView.");
            }

            if (_world.Wallet == null || _combat.SelectionStance == null || _fortification.FortifyMenu == null)
            {
                throw new InvalidOperationException(
                    $"List {nameof(WorldInstaller)}, {nameof(CombatInstaller)} and {nameof(FortificationInstaller)} before {nameof(HudInstaller)}.");
            }
        }
    }
}

using System;
using Stilargo.Core.Fortification;
using Stilargo.Core.Fog;
using Stilargo.Core.Hud;
using Stilargo.Core.Performance;
using Stilargo.Gameplay.Audio;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Fortification;
using Stilargo.Gameplay.Interiors;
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
            if (_combat.HouseSearch != null)
            {
                var roomSearch = new RoomSearchMenu(_combat.SelectionController.Selection, _combat.HouseSearch)
                    .WithDirections(_combat.OpeningInterior, (cell, level) => _world.StartHouse.Frame.CellCentre(cell, level).ToNumerics())
                    .WithSight(point => _world.StartHouse.ViewedFloor == _world.StartHouse.Frame.FloorOf(point.ToUnity())
                        && _world.VisibilityGrid.IsVisible(new WorldPoint(point.X, point.Y, point.Z)));
                content = content.WithRoomSearch(roomSearch);
            }

            if (_combat.DoorActions != null)
            {
                StartHouse house = _world.StartHouse;
                var doors = new DoorMenu(_combat.SelectionController.Selection, _world.Doors, _combat.DoorActions)
                    .WithSight(door => door.Floor == Math.Max(0, house.ViewedFloor)
                        && _world.VisibilityGrid.IsVisible(new WorldPoint(door.Spot.Centre.X, door.Spot.Centre.Y, door.Spot.Centre.Z)));
                content = content.WithDoorMenu(doors);
            }

            var pauseMenu = new PauseMenu(_world.Wallet, new ApplicationQuitter());
            _view.UseStealthOrders(_combat.StealthOrders, _combat.GearMenu);
            _view.Construct(content, context.PlayerInput, pauseMenu);
            _view.ShowHealthBars(_combat.HealthBars, _combat.Camera);
            if (content.RoomSearchMenu != null)
            {
                _view.ShowRoomSearch(_combat.Camera, context.Config.StartHouseLook);
            }

            if (content.DoorMenu != null)
            {
                _view.ShowDoors(_combat.Camera);
            }
            _view.UseClickSound(_audio.Sounds);
            _combat.SelectionController.UseUiPointerBlocker(_view);
            ShowFrameRate(context.Config.Performance);
        }

        // Added at runtime so the counter needs no scene change.
        private void ShowFrameRate(PerformanceSettings settings)
        {
            if (!settings.IsFrameRateShown)
            {
                return;
            }

            gameObject.AddComponent<FrameRateOverlay>().Construct(new FrameRateMeter(settings));
        }

        private GameOptions CreateOptions(GameContext context)
        {
            var options = new GameOptions(context.CameraControls, _world.VisibilityGrid);
            if (context.Graphics != null)
            {
                options.WithGraphics(new GraphicsMenu(context.Graphics));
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

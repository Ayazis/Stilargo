using System;
using System.Collections.Generic;
using Stilargo.Core.Difficulties;
using Stilargo.Core.Fog;
using Stilargo.Core.Input;

namespace Stilargo.Core.Hud
{
    /// <summary>The play options the settings page changes: the difficulty, the camera preset, whether the fog of war is on and whether the AI commands the player's side.</summary>
    public sealed class GameOptions
    {
        public const string DifficultyRestartNote = "Restart to play on it.";
        public const string GodModeNote = "God mode is on now; the rest needs a restart.";

        private readonly CameraControlChoice _cameraControls;
        private readonly VisibilityGrid _fog;
        private DifficultyChoice _difficulty;
        private IAiVsAiToggle _aiVsAi;
        private IAiProfileToggle _rivalAi;
        private IAiProfileToggle _playerAi;

        public GameOptions(CameraControlChoice cameraControls, VisibilityGrid fog)
        {
            _cameraControls = cameraControls ?? throw new ArgumentNullException(nameof(cameraControls));
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
        }

        public string CameraPresetLabel => $"Camera: {_cameraControls.Current.Name}";

        public IReadOnlyList<ControlHint> CameraHints => CameraControlHints.For(_cameraControls.Current);

        public string FogLabel => _fog.IsFogEnabled ? "Fog of war: on" : "Fog of war: off";

        public bool HasDifficulty => _difficulty != null;

        public string DifficultyLabel => $"Difficulty: {RequireDifficulty().Picked.Name}";

        /// <summary>What the picked difficulty means, and that it takes a restart when this match is played on another.</summary>
        public string DifficultyDescription => RequireDifficulty().NeedsRestart
            ? $"{_difficulty.Picked.Description} {RestartNote}"
            : _difficulty.Picked.Description;

        private string RestartNote => _difficulty.Picked.IsPlayerInvulnerable ? GodModeNote : DifficultyRestartNote;

        public GameOptions WithDifficulty(DifficultyChoice difficulty)
        {
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            return this;
        }

        public void NextDifficulty()
        {
            RequireDifficulty().PickNext();
        }

        private DifficultyChoice RequireDifficulty()
        {
            return _difficulty ?? throw new InvalidOperationException("This match has no difficulties.");
        }

        /// <summary>The graphics page of the Esc menu; null when the match has none.</summary>
        public GraphicsMenu Graphics { get; private set; }

        public bool HasGraphics => Graphics != null;

        public GameOptions WithGraphics(GraphicsMenu graphics)
        {
            Graphics = graphics ?? throw new ArgumentNullException(nameof(graphics));
            return this;
        }

        /// <summary>The lighting page of the Esc menu; null when the match has none.</summary>
        public LightingMenu Lighting { get; private set; }

        public bool HasLighting => Lighting != null;

        public GameOptions WithLighting(LightingMenu lighting)
        {
            Lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            return this;
        }

        /// <summary>Photo mode, entered from the Esc menu; null when the match has none.</summary>
        public PhotoMode PhotoMode { get; private set; }

        public bool HasPhotoMode => PhotoMode != null;

        public GameOptions WithPhotoMode(PhotoMode photoMode)
        {
            PhotoMode = photoMode ?? throw new ArgumentNullException(nameof(photoMode));
            return this;
        }

        /// <summary>True when the match can hand the player's side to the AI.</summary>
        public bool HasAiVsAi => _aiVsAi != null;

        public string AiVsAiLabel => _aiVsAi != null && _aiVsAi.IsOn ? "AI vs AI: on" : "AI vs AI: off";

        public GameOptions WithAiVsAi(IAiVsAiToggle aiVsAi)
        {
            _aiVsAi = aiVsAi ?? throw new ArgumentNullException(nameof(aiVsAi));
            return this;
        }

        public void ToggleAiVsAi()
        {
            if (_aiVsAi == null)
            {
                throw new InvalidOperationException("This match has no AI for the player's side.");
            }

            _aiVsAi.Toggle();
        }

        /// <summary>True when the match lets the player pick each AI's style and difficulty.</summary>
        public bool HasAiProfiles => _rivalAi != null;

        public string RivalStyleLabel => $"Red AI style: {RequireProfiles(_rivalAi).StyleName}";

        public string RivalDifficultyLabel => $"Red AI difficulty: {RequireProfiles(_rivalAi).DifficultyName}";

        public string PlayerAiStyleLabel => $"Blue AI style (AI vs AI): {RequireProfiles(_playerAi).StyleName}";

        public string PlayerAiDifficultyLabel => $"Blue AI difficulty (AI vs AI): {RequireProfiles(_playerAi).DifficultyName}";

        /// <param name="rivalAi">The rival's (Red) AI.</param>
        /// <param name="playerAi">The AI that commands the player's side (Blue) in AI-versus-AI mode.</param>
        public GameOptions WithAiProfiles(IAiProfileToggle rivalAi, IAiProfileToggle playerAi)
        {
            _rivalAi = rivalAi ?? throw new ArgumentNullException(nameof(rivalAi));
            _playerAi = playerAi ?? throw new ArgumentNullException(nameof(playerAi));
            return this;
        }

        public void NextRivalStyle()
        {
            RequireProfiles(_rivalAi).NextStyle();
        }

        public void NextRivalDifficulty()
        {
            RequireProfiles(_rivalAi).NextDifficulty();
        }

        public void NextPlayerAiStyle()
        {
            RequireProfiles(_playerAi).NextStyle();
        }

        public void NextPlayerAiDifficulty()
        {
            RequireProfiles(_playerAi).NextDifficulty();
        }

        public void NextCameraPreset()
        {
            _cameraControls.Next();
        }

        private static IAiProfileToggle RequireProfiles(IAiProfileToggle profile)
        {
            if (profile == null)
            {
                throw new InvalidOperationException("This match offers no AI styles or difficulties.");
            }

            return profile;
        }

        public void ToggleFog()
        {
            if (_fog.IsFogEnabled)
            {
                _fog.DisableFog();
                return;
            }

            _fog.EnableFog();
        }
    }
}

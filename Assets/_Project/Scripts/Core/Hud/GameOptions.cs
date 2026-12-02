using System;
using System.Collections.Generic;
using Stilargo.Core.Fog;
using Stilargo.Core.Input;

namespace Stilargo.Core.Hud
{
    /// <summary>The play options the settings page changes: the camera preset, whether the fog of war is on and whether the AI commands the player's side.</summary>
    public sealed class GameOptions
    {
        private readonly CameraControlChoice _cameraControls;
        private readonly VisibilityGrid _fog;
        private IAiVsAiToggle _aiVsAi;

        public GameOptions(CameraControlChoice cameraControls, VisibilityGrid fog)
        {
            _cameraControls = cameraControls ?? throw new ArgumentNullException(nameof(cameraControls));
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
        }

        public string CameraPresetLabel => $"Camera: {_cameraControls.Current.Name}";

        public IReadOnlyList<ControlHint> CameraHints => CameraControlHints.For(_cameraControls.Current);

        public string FogLabel => _fog.IsFogEnabled ? "Fog of war: on" : "Fog of war: off";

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

        public void NextCameraPreset()
        {
            _cameraControls.Next();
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

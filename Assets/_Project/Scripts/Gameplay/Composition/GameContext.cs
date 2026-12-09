using System;
using Stilargo.Core.Input;
using Stilargo.Core.Rendering;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Shared services the bootstrapper creates and hands to every installer.
    /// </summary>
    public sealed class GameContext
    {
        public GameContext(IPlayerInput playerInput, GameConfig config, CameraControlChoice cameraControls)
        {
            PlayerInput = playerInput ?? throw new ArgumentNullException(nameof(playerInput));
            Config = config ?? throw new ArgumentNullException(nameof(config));
            CameraControls = cameraControls ?? throw new ArgumentNullException(nameof(cameraControls));
        }

        public IPlayerInput PlayerInput { get; }

        public GameConfig Config { get; }

        /// <summary>The camera preset picked in the settings menu; the player input follows it.</summary>
        public CameraControlChoice CameraControls { get; }

        /// <summary>The player's graphics choices; null until <see cref="WithGraphics"/> is called by the bootstrapper.</summary>
        public GraphicsOptions Graphics { get; private set; }

        /// <summary>Soldiers recruited during the match; installers that set up units subscribe to finish recruits too.</summary>
        public RecruitedUnits Recruits { get; } = new RecruitedUnits();

        public GameContext WithGraphics(GraphicsOptions graphics)
        {
            Graphics = graphics ?? throw new ArgumentNullException(nameof(graphics));
            return this;
        }
    }
}

using System;
using System.Numerics;
using Stilargo.Core.Camera;
using Stilargo.Core.Input;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// The player's controls while peeking, matching the camera's: left and right keys move the peek, up and down keys
    /// tilt, turn keys swivel, and a camera drag swivels and tilts with the mouse.
    /// </summary>
    public sealed class PeekSteering
    {
        private readonly DoorSettings _settings;

        public PeekSteering(DoorSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>This frame's movement, turning at the camera's own speeds. Nothing moves while the game is paused.</summary>
        public PeekLook Read(IPlayerInput input, OrbitSettings camera, float seconds)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (seconds <= 0f)
            {
                return default;
            }

            Vector2 drag = input.IsOrbitDragHeld ? input.PointerDelta * camera.DragDegreesPerPixel : Vector2.Zero;
            float turn = input.PanAxis.X * _settings.PeekTurnDegreesPerSecond * seconds;
            float tilt = (input.PanAxis.Y * _settings.PeekCameraTiltDegreesPerSecond * seconds) + drag.Y;
            float swivel = (input.TurnAxis * camera.TurnDegreesPerSecond * seconds) + drag.X;
            return new PeekLook(turn, tilt, swivel);
        }
    }
}

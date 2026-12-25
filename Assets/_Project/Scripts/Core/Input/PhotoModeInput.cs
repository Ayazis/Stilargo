using System;
using System.Numerics;
using Stilargo.Core.Hud;

namespace Stilargo.Core.Input
{
    /// <summary>
    /// The player's input as the game sees it: in photo mode only the camera controls, Esc and the photo mode key get
    /// through, so a click or a key press gives no order to the frozen game.
    /// </summary>
    public sealed class PhotoModeInput : IPlayerInput
    {
        private readonly IPlayerInput _input;
        private readonly PhotoMode _photoMode;

        public PhotoModeInput(IPlayerInput input, PhotoMode photoMode)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _photoMode = photoMode ?? throw new ArgumentNullException(nameof(photoMode));
        }

        public Vector2 PanAxis => _input.PanAxis;

        // The wheel scrolls the lighting menu, so over it the view stays put.
        public float ZoomDelta => _photoMode.IsActive && _photoMode.IsPointerOverMenu ? 0f : _input.ZoomDelta;

        public Vector2 PointerScreenPosition => _input.PointerScreenPosition;

        public Vector2 PointerDelta => _input.PointerDelta;

        public float TurnAxis => _input.TurnAxis;

        public bool IsOrbitDragHeld => _input.IsOrbitDragHeld;

        // The lighting menu sits at the screen edge, where reaching for it would push the view away.
        public bool IsEdgeScrollEnabled => IsPlaying && _input.IsEdgeScrollEnabled;

        public bool WasSelectPressedThisFrame => IsPlaying && _input.WasSelectPressedThisFrame;

        public bool IsSelectHeld => IsPlaying && _input.IsSelectHeld;

        // A release starts nothing, and a drag that began before photo mode must still end.
        public bool WasSelectReleasedThisFrame => _input.WasSelectReleasedThisFrame;

        public bool WasCommandPressedThisFrame => IsPlaying && _input.WasCommandPressedThisFrame;

        public bool IsQueueModifierHeld => IsPlaying && _input.IsQueueModifierHeld;

        public bool WasCycleFormationPressedThisFrame => IsPlaying && _input.WasCycleFormationPressedThisFrame;

        public bool WasAggressiveStancePressedThisFrame => IsPlaying && _input.WasAggressiveStancePressedThisFrame;

        public bool WasDefensiveStancePressedThisFrame => IsPlaying && _input.WasDefensiveStancePressedThisFrame;

        public bool WasHoldStancePressedThisFrame => IsPlaying && _input.WasHoldStancePressedThisFrame;

        public bool WasCrouchTogglePressedThisFrame => IsPlaying && _input.WasCrouchTogglePressedThisFrame;

        public bool WasProneTogglePressedThisFrame => IsPlaying && _input.WasProneTogglePressedThisFrame;

        public bool WasPeekPressedThisFrame => IsPlaying && _input.WasPeekPressedThisFrame;

        public bool WasLightTogglePressedThisFrame => IsPlaying && _input.WasLightTogglePressedThisFrame;

        public bool WasPauseMenuPressedThisFrame => _input.WasPauseMenuPressedThisFrame;

        public bool WasPhotoModePressedThisFrame => _input.WasPhotoModePressedThisFrame;

        private bool IsPlaying => !_photoMode.IsActive;
    }
}

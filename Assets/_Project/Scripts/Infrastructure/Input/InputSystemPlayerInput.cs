using System;
using Stilargo.Core.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using NumericsVector2 = System.Numerics.Vector2;
using UnityVector2 = UnityEngine.Vector2;

namespace Stilargo.Infrastructure.Input
{
    /// <summary>
    /// <see cref="IPlayerInput"/> backed by the Input System. The actions are built in code
    /// rather than from an .inputactions asset so there is no editor-generated wrapper to keep in sync.
    /// </summary>
    /// <remarks>
    /// A plain C# class instead of a MonoBehaviour: it has no scene presence of its own, so the
    /// composition root owns its lifetime explicitly through Enable, Disable and Dispose.
    /// </remarks>
    public sealed class InputSystemPlayerInput : IPlayerInput, IDisposable
    {
        private const string ActionMapName = "Player";
        private const string PanActionName = "Pan";
        private const string ZoomActionName = "Zoom";
        private const string PointerActionName = "Pointer";
        private const string PointerDeltaActionName = "PointerDelta";
        private const string TurnActionName = "Turn";
        private const string OrbitDragActionName = "OrbitDrag";
        private const string SelectActionName = "Select";
        private const string CommandActionName = "Command";
        private const string QueueModifierActionName = "QueueModifier";
        private const string CycleFormationActionName = "CycleFormation";
        private const string AggressiveStanceActionName = "AggressiveStance";
        private const string DefensiveStanceActionName = "DefensiveStance";
        private const string HoldStanceActionName = "HoldStance";
        private const string CrouchToggleActionName = "CrouchToggle";
        private const string ProneToggleActionName = "ProneToggle";
        private const string PeekActionName = "Peek";
        private const string LightToggleActionName = "LightToggle";
        private const string PauseMenuActionName = "PauseMenu";
        private const string PhotoModeActionName = "PhotoMode";

        private const string Vector2ControlType = "Vector2";
        private const string AxisControlType = "Axis";

        private const float UniformScrollUnitsPerNotch = 1f;
        private const float WindowsRawScrollUnitsPerNotch = 120f;

        // A right-click that moves less than this is an order; further, it orbits the camera (right-mouse presets).
        private const float RightDragThresholdPixels = 6f;

        private readonly InputActionMap _actionMap;
        private readonly InputAction _pan;
        private readonly InputAction _zoom;
        private readonly InputAction _pointer;
        private readonly InputAction _pointerDelta;
        private readonly InputAction _turn;
        private readonly InputAction _orbitDrag;
        private readonly InputAction _select;
        private readonly InputAction _command;
        private readonly InputAction _queueModifier;
        private readonly InputAction _cycleFormation;
        private readonly InputAction _aggressiveStance;
        private readonly InputAction _defensiveStance;
        private readonly InputAction _holdStance;
        private readonly InputAction _crouchToggle;
        private readonly InputAction _proneToggle;
        private readonly InputAction _peek;
        private readonly InputAction _lightToggle;
        private readonly InputAction _pauseMenu;
        private readonly InputAction _photoMode;
        private readonly float _scrollUnitsPerNotch;
        private readonly CameraControlChoice _controls;
        private readonly DragOrClick _rightButton = new DragOrClick(RightDragThresholdPixels);
        private int _rightButtonFrame = -1;

        private bool _isDisposed;

        public InputSystemPlayerInput(CameraControlChoice controls)
        {
            _controls = controls ?? throw new ArgumentNullException(nameof(controls));
            _actionMap = new InputActionMap(ActionMapName);
            _pan = CreatePanAction(_actionMap);
            _zoom = _actionMap.AddAction(ZoomActionName, InputActionType.Value, InputBindingPaths.MouseScrollY, expectedControlLayout: AxisControlType);
            _pointer = _actionMap.AddAction(PointerActionName, InputActionType.Value, InputBindingPaths.PointerPosition, expectedControlLayout: Vector2ControlType);
            _pointerDelta = _actionMap.AddAction(PointerDeltaActionName, InputActionType.Value, InputBindingPaths.PointerDelta, expectedControlLayout: Vector2ControlType);
            _turn = CreateTurnAction(_actionMap);
            _orbitDrag = _actionMap.AddAction(OrbitDragActionName, InputActionType.Button, InputBindingPaths.MouseMiddleButton);
            _select = _actionMap.AddAction(SelectActionName, InputActionType.Button, InputBindingPaths.MouseLeftButton);
            _command = _actionMap.AddAction(CommandActionName, InputActionType.Button, InputBindingPaths.MouseRightButton);
            _queueModifier = CreateQueueModifierAction(_actionMap);
            _cycleFormation = _actionMap.AddAction(CycleFormationActionName, InputActionType.Button, InputBindingPaths.KeyF);
            _aggressiveStance = _actionMap.AddAction(AggressiveStanceActionName, InputActionType.Button, InputBindingPaths.Key1);
            _defensiveStance = _actionMap.AddAction(DefensiveStanceActionName, InputActionType.Button, InputBindingPaths.Key2);
            _holdStance = _actionMap.AddAction(HoldStanceActionName, InputActionType.Button, InputBindingPaths.Key3);
            _crouchToggle = _actionMap.AddAction(CrouchToggleActionName, InputActionType.Button, InputBindingPaths.KeyLeftCtrl);
            _crouchToggle.AddBinding(InputBindingPaths.KeyRightCtrl);
            _proneToggle = _actionMap.AddAction(ProneToggleActionName, InputActionType.Button, InputBindingPaths.KeyZ);
            _peek = _actionMap.AddAction(PeekActionName, InputActionType.Button, InputBindingPaths.KeyV);
            _lightToggle = _actionMap.AddAction(LightToggleActionName, InputActionType.Button, InputBindingPaths.KeyL);
            _pauseMenu = _actionMap.AddAction(PauseMenuActionName, InputActionType.Button, InputBindingPaths.KeyEscape);
            _photoMode = _actionMap.AddAction(PhotoModeActionName, InputActionType.Button, InputBindingPaths.KeyP);
            _scrollUnitsPerNotch = ResolveScrollUnitsPerNotch();
        }

        public NumericsVector2 PanAxis => ToNumerics(_pan.ReadValue<UnityVector2>());

        public float ZoomDelta => _zoom.ReadValue<float>() / _scrollUnitsPerNotch;

        public NumericsVector2 PointerScreenPosition => ToNumerics(_pointer.ReadValue<UnityVector2>());

        public NumericsVector2 PointerDelta => ToNumerics(_pointerDelta.ReadValue<UnityVector2>());

        public float TurnAxis => _turn.ReadValue<float>();

        public bool IsOrbitDragHeld => IsRightMouseOrbit ? RightButton().IsDragging : _orbitDrag.IsPressed();

        public bool IsEdgeScrollEnabled => _controls.Current.UsesEdgeScroll;

        public bool WasSelectPressedThisFrame => _select.WasPressedThisFrame();

        public bool IsSelectHeld => _select.IsPressed();

        public bool WasSelectReleasedThisFrame => _select.WasReleasedThisFrame();

        // With right-mouse orbit an order waits for the release, because only then is it clear the press was no drag.
        public bool WasCommandPressedThisFrame => IsRightMouseOrbit ? RightButton().WasClicked : _command.WasPressedThisFrame();

        private bool IsRightMouseOrbit => _controls.Current.OrbitButton == OrbitButton.Right;

        public bool IsQueueModifierHeld => _queueModifier.IsPressed();

        public bool WasCycleFormationPressedThisFrame => _cycleFormation.WasPressedThisFrame();

        public bool WasAggressiveStancePressedThisFrame => _aggressiveStance.WasPressedThisFrame();

        public bool WasDefensiveStancePressedThisFrame => _defensiveStance.WasPressedThisFrame();

        public bool WasHoldStancePressedThisFrame => _holdStance.WasPressedThisFrame();

        public bool WasCrouchTogglePressedThisFrame => _crouchToggle.WasPressedThisFrame();

        public bool WasProneTogglePressedThisFrame => _proneToggle.WasPressedThisFrame();

        public bool WasPeekPressedThisFrame => _peek.WasPressedThisFrame();

        public bool WasLightTogglePressedThisFrame => _lightToggle.WasPressedThisFrame();

        public bool WasPauseMenuPressedThisFrame => _pauseMenu.WasPressedThisFrame();

        public bool WasPhotoModePressedThisFrame => _photoMode.WasPressedThisFrame();

        public void Enable()
        {
            ThrowIfDisposed();
            _actionMap.Enable();
        }

        public void Disable()
        {
            ThrowIfDisposed();
            _actionMap.Disable();
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _actionMap.Disable();
            _actionMap.Dispose();
            _isDisposed = true;
        }

        private static InputAction CreatePanAction(InputActionMap actionMap)
        {
            InputAction pan = actionMap.AddAction(PanActionName, InputActionType.Value, expectedControlLayout: Vector2ControlType);

            // One composite with two bindings per direction, so WASD and the arrow keys
            // combine into a single normalized direction instead of competing for control.
            pan.AddCompositeBinding(InputBindingPaths.Vector2DComposite)
                .With(InputBindingPaths.CompositeUp, InputBindingPaths.KeyW)
                .With(InputBindingPaths.CompositeUp, InputBindingPaths.KeyUpArrow)
                .With(InputBindingPaths.CompositeDown, InputBindingPaths.KeyS)
                .With(InputBindingPaths.CompositeDown, InputBindingPaths.KeyDownArrow)
                .With(InputBindingPaths.CompositeLeft, InputBindingPaths.KeyA)
                .With(InputBindingPaths.CompositeLeft, InputBindingPaths.KeyLeftArrow)
                .With(InputBindingPaths.CompositeRight, InputBindingPaths.KeyD)
                .With(InputBindingPaths.CompositeRight, InputBindingPaths.KeyRightArrow);

            return pan;
        }

        private static InputAction CreateTurnAction(InputActionMap actionMap)
        {
            InputAction turn = actionMap.AddAction(TurnActionName, InputActionType.Value, expectedControlLayout: AxisControlType);
            turn.AddCompositeBinding(InputBindingPaths.AxisComposite)
                .With(InputBindingPaths.CompositeNegative, InputBindingPaths.KeyQ)
                .With(InputBindingPaths.CompositePositive, InputBindingPaths.KeyE);
            return turn;
        }

        private static InputAction CreateQueueModifierAction(InputActionMap actionMap)
        {
            InputAction queueModifier = actionMap.AddAction(QueueModifierActionName, InputActionType.Button, InputBindingPaths.KeyLeftShift);
            queueModifier.AddBinding(InputBindingPaths.KeyRightShift);
            return queueModifier;
        }

        /// <summary>
        /// Gameplay tunes zoom speed per notch, so the delta must mean the same on every machine.
        /// The Input System's default setting already reports one notch as 1. A project switched to the
        /// platform-specific range gets Windows' raw 120 per notch, which would zoom 120 times too fast;
        /// other platforms report about 1 per notch in either mode.
        /// </summary>
        private static float ResolveScrollUnitsPerNotch()
        {
            if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms)
            {
                return UniformScrollUnitsPerNotch;
            }

            if (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor)
            {
                return WindowsRawScrollUnitsPerNotch;
            }

            return UniformScrollUnitsPerNotch;
        }

        // Updated at most once per frame, on first use, so every reader in that frame sees the same state.
        private DragOrClick RightButton()
        {
            if (_rightButtonFrame != Time.frameCount)
            {
                _rightButtonFrame = Time.frameCount;
                _rightButton.Update(_command.IsPressed(), ToNumerics(_pointer.ReadValue<UnityVector2>()));
            }

            return _rightButton;
        }

        private static NumericsVector2 ToNumerics(UnityVector2 value)
        {
            return new NumericsVector2(value.x, value.y);
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(InputSystemPlayerInput));
            }
        }
    }
}

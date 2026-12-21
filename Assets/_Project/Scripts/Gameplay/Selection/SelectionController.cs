using System;
using System.Collections.Generic;
using Stilargo.Core.Hud;
using Stilargo.Core.Input;
using Stilargo.Core.Selection;
using UnityEngine;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>
    /// Turns left-mouse clicks and drags into selection changes. A click picks the unit under the pointer,
    /// a drag picks every unit inside the box; the queue modifier adds instead of replacing.
    /// </summary>
    public sealed class SelectionController : MonoBehaviour
    {
        private const float DefaultDragThresholdPixels = 6f;

        [SerializeField] private float _dragThresholdPixels = DefaultDragThresholdPixels;

        private IPlayerInput _input;
        private UnityEngine.Camera _camera;
        private IReadOnlyList<ISelectable> _units;
        private IScreenProjector _projector;
        private UnitSelection _selection;
        private readonly List<IWorldClickHandler> _clickHandlers = new List<IWorldClickHandler>();
        private IUiPointerBlocker _uiPointerBlocker = new NoUiPointerBlocker();

        public UnitSelection Selection
        {
            get
            {
                if (_selection == null)
                {
                    throw new InvalidOperationException($"{nameof(SelectionController)} used before {nameof(Construct)}.");
                }

                return _selection;
            }
        }

        public SelectionDrag Drag { get; private set; }

        /// <summary>The camera clicks are cast from; null until <see cref="Construct"/>.</summary>
        public UnityEngine.Camera ViewCamera => _camera;

        /// <summary>True while the pointer is over the HUD, where clicks select nothing.</summary>
        public bool IsPointerOverUi => _uiPointerBlocker.IsPointerOverUi;

        /// <summary>Raised for a click (not a box drag) that hit something other than a unit, with the point it hit.</summary>
        public event Action<Vector3> WorldClicked;

        public void Construct(IPlayerInput input, UnityEngine.Camera camera, IReadOnlyList<ISelectable> units)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            _input = input ?? throw new ArgumentNullException(nameof(input));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _camera = camera;
            _projector = new CameraScreenProjector(camera);
            _selection = new UnitSelection();
            Drag = new SelectionDrag(_dragThresholdPixels);
        }

        /// <summary>Makes presses on the HUD start no selection drag. Without it the HUD never blocks clicks.</summary>
        public void UseUiPointerBlocker(IUiPointerBlocker uiPointerBlocker)
        {
            _uiPointerBlocker = uiPointerBlocker ?? throw new ArgumentNullException(nameof(uiPointerBlocker));
        }

        /// <summary>
        /// Asks the handlers about every click on the world, in the order added; a click one of them uses leaves the
        /// selection alone.
        /// </summary>
        public void AddClickHandler(IWorldClickHandler clickHandler)
        {
            _clickHandlers.Add(clickHandler ?? throw new ArgumentNullException(nameof(clickHandler)));
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }

            System.Numerics.Vector2 pointer = _input.PointerScreenPosition;

            if (_input.WasSelectPressedThisFrame)
            {
                if (!_uiPointerBlocker.IsPointerOverUi)
                {
                    Drag.Begin(pointer);
                }

                return;
            }

            if (!Drag.IsActive)
            {
                return;
            }

            Drag.MoveTo(pointer);

            if (_input.WasSelectReleasedThisFrame || !_input.IsSelectHeld)
            {
                Drag.End();
                if (!IsClickUsed())
                {
                    ApplySelection(PickedUnits());
                }
            }
        }

        private bool IsClickUsed()
        {
            if (Drag.IsBox)
            {
                return false;
            }

            Ray ray = _camera.ScreenPointToRay(Drag.CurrentPoint.ToScreenPoint());
            foreach (IWorldClickHandler handler in _clickHandlers)
            {
                if (handler.TryHandleClick(ray))
                {
                    return true;
                }
            }

            return false;
        }

        private IReadOnlyList<ISelectable> PickedUnits()
        {
            if (Drag.IsBox)
            {
                return BoxSelection.Within(Drag.Rect, _units, _projector);
            }

            Ray ray = _camera.ScreenPointToRay(Drag.CurrentPoint.ToScreenPoint());
            if (!Physics.Raycast(ray, out RaycastHit hit))
            {
                return Array.Empty<ISelectable>();
            }

            ISelectable clicked = hit.collider.GetComponentInParent<ISelectable>();
            if (clicked == null)
            {
                WorldClicked?.Invoke(hit.point);
                return Array.Empty<ISelectable>();
            }

            return new[] { clicked };
        }

        private void ApplySelection(IReadOnlyList<ISelectable> picked)
        {
            if (_input.IsQueueModifierHeld)
            {
                _selection.Add(picked);
                return;
            }

            _selection.Replace(picked);
        }
    }
}

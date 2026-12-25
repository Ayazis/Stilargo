using System;
using System.Collections.Generic;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Mutants;
using Stilargo.Gameplay.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Selection
{
    /// <summary>
    /// Under the pointer, units, enemies, buildings and usable doors and containers get a white outline and the cursor changes shape; whatever the
    /// player newly selects flashes white for a moment. Nothing is hovered over the HUD or while dragging a box.
    /// </summary>
    public sealed class PointerHighlighter : MonoBehaviour, IMarkerDisplay
    {
        private const float HoveredOutline = 1f;
        private const float NoOutline = 0f;

        private readonly List<HighlightDraw> _draws = new List<HighlightDraw>();
        private readonly HashSet<ISelectable> _previouslySelected = new HashSet<ISelectable>();

        private PointerHighlightSetup _setup;
        private SelectionHighlightPass _pass;
        private HoverCursor _cursor;
        private SelectionFlash<GameObject> _flash;
        private StealthRings _stealth;
        private bool _isHidden;

        private bool IsConstructed => _setup != null;

        private UnitSelection Units => _setup.Controller.Selection;

        public void Construct(PointerHighlightSetup setup)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{nameof(PointerHighlighter)} is already constructed.");
            }

            if (setup == null)
            {
                throw new ArgumentNullException(nameof(setup));
            }

            if (!setup.IsComplete)
            {
                throw new ArgumentException($"{nameof(PointerHighlightSetup)} needs {nameof(PointerHighlightSetup.WithLook)}.", nameof(setup));
            }

            _setup = setup;
            _flash = new SelectionFlash<GameObject>(setup.Settings);
            _cursor = new HoverCursor();
            _stealth = new StealthRings(transform);
            _pass = new SelectionHighlightPass(setup.Shader, setup.Settings);
            AddPassVolume();
            Units.Changed += OnUnitsChanged;
            _setup.Buildings.Changed += OnBuildingChanged;
        }

        /// <summary>No outline, no rings and the system's own cursor until <see cref="ShowMarkers"/>.</summary>
        public void HideMarkers()
        {
            _isHidden = true;
            _pass.enabled = false;
            _cursor.Show(HoverKind.None);
            _setup.Interactions?.ClearHover();
        }

        public void ShowMarkers()
        {
            _isHidden = false;
            _pass.enabled = true;
        }

        private void OnDestroy()
        {
            if (!IsConstructed)
            {
                return;
            }

            Units.Changed -= OnUnitsChanged;
            _setup.Buildings.Changed -= OnBuildingChanged;
            _cursor.Dispose();
            _stealth.Dispose();
        }

        private void Update()
        {
            if (!IsConstructed || _isHidden)
            {
                return;
            }

            // Unscaled, so the flash still plays while the game is paused or sped up.
            _flash.Tick(Time.unscaledDeltaTime);
            HoverTarget hover = PickHover();
            _stealth.Show(Units, hover.Look);
            _cursor.Show(hover.Kind);
            CollectDraws(hover.Look);
            _pass.Show(_draws);
        }

        private void AddPassVolume()
        {
            CustomPassVolume volume = gameObject.AddComponent<CustomPassVolume>();
            volume.isGlobal = true;
            volume.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;
            volume.customPasses.Add(_pass);
        }

        private HoverTarget PickHover()
        {
            SelectionController controller = _setup.Controller;
            bool isBoxDragging = controller.Drag.IsActive && controller.Drag.IsBox;
            if (controller.IsPointerOverUi || isBoxDragging)
            {
                _setup.Interactions?.ClearHover();
                return HoverTarget.Nothing;
            }

            System.Numerics.Vector2 pointer = _setup.Input.PointerScreenPosition;
            var screenPoint = new Vector2(pointer.X, pointer.Y);
            if (_setup.Interactions != null && _setup.Interactions.Hover(controller.ViewCamera.ScreenPointToRay(screenPoint)))
            {
                return TargetOf(_setup.Interactions.Hovered);
            }

            return _setup.Picker.Pick(screenPoint);
        }

        // Only what a click would work on lights up; the hint still says why the rest doesn't.
        private static HoverTarget TargetOf(InteractionSpot spot)
        {
            bool isUsable = spot.Interaction.CanClick || spot.Interaction.CanRightClick;
            return isUsable ? new HoverTarget(spot.Look, HoverKind.Interaction) : HoverTarget.Nothing;
        }

        private void CollectDraws(GameObject hovered)
        {
            _draws.Clear();
            HighlightRenderers looks = _setup.Picker.Looks;
            if (hovered != null)
            {
                _draws.Add(new HighlightDraw(looks.Of(hovered), HoveredOutline, _flash.OpacityOf(hovered)));
            }

            foreach (GameObject flashing in _flash.Flashing)
            {
                if (flashing != null && flashing != hovered)
                {
                    _draws.Add(new HighlightDraw(looks.Of(flashing), NoOutline, _flash.OpacityOf(flashing)));
                }
            }
        }

        private void OnUnitsChanged()
        {
            foreach (ISelectable unit in Units.Selected)
            {
                if (!_previouslySelected.Contains(unit) && unit is Component component && component != null)
                {
                    _flash.Start(component.gameObject);
                }
            }

            _previouslySelected.Clear();
            _previouslySelected.UnionWith(Units.Selected);
        }

        private void OnBuildingChanged()
        {
            BuildingSelection buildings = _setup.Buildings;
            if (buildings.HasSelection && _setup.Picker.TryFindModel(buildings.Selected, out GameObject model))
            {
                _flash.Start(model);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Stilargo.Core.Formations;
using Stilargo.Core.Input;
using Stilargo.Core.Orders;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Selection;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Orders
{
    /// <summary>
    /// Turns right clicks on the ground into formation moves for the selected units,
    /// queued while the queue modifier is held. A double right click makes them jog; otherwise they walk.
    /// The cycle key switches formation.
    /// </summary>
    public sealed class MoveOrderController : MonoBehaviour
    {
        private const float DefaultFormationSpacing = 2.5f;

        // How far from the clicked point we look for walkable NavMesh before ignoring the click.
        private const float MaxNavMeshSnapDistance = 2f;

        private const string FormationTypeSuffix = "Formation";

        // How far the pointer may wander between the two clicks of a double click.
        private const float DoubleClickRadiusPixels = 24f;

        [SerializeField] private float _formationSpacing = DefaultFormationSpacing;

        private IPlayerInput _input;
        private UnityEngine.Camera _camera;
        private UnitSelection _selection;
        private FormationCycle _cycle;
        private GroupMoveOrder _order;
        private readonly List<IPointerCommandHandler> _handlers = new List<IPointerCommandHandler>();
        private Func<Vector3, bool> _isDestinationAllowed = destination => true;
        private readonly ScreenDoubleClick _doubleClick = new ScreenDoubleClick(DoubleClick.DefaultWindowSeconds, DoubleClickRadiusPixels);

        /// <summary>Raised with the destination each time a move order is given.</summary>
        public event Action<Vector3> MoveOrdered;

        /// <summary>Raised with the ordered units just before a move order (new or queued) is given to them.</summary>
        public event Action<IReadOnlyList<ISelectable>> UnitsMoveOrdered;

        /// <summary>Raised when a double right click asks the selected units to jog, before they do.</summary>
        public event Action JogOrdered;

        /// <summary>Display name of the current formation, e.g. "Line".</summary>
        public string CurrentFormationName
        {
            get
            {
                if (_cycle == null)
                {
                    throw new InvalidOperationException($"{nameof(MoveOrderController)} used before {nameof(Construct)}.");
                }

                string typeName = _cycle.Current.GetType().Name;
                if (!typeName.EndsWith(FormationTypeSuffix, StringComparison.Ordinal))
                {
                    return typeName;
                }

                return typeName.Substring(0, typeName.Length - FormationTypeSuffix.Length);
            }
        }

        public void Construct(IPlayerInput input, UnityEngine.Camera camera, UnitSelection selection)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            _input = input ?? throw new ArgumentNullException(nameof(input));
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _camera = camera;
            _cycle = new FormationCycle(new IFormation[]
            {
                new LineFormation(_formationSpacing),
                new BoxFormation(_formationSpacing),
            });
            _order = new GroupMoveOrder(_cycle.Current);
        }

        /// <summary>Move orders only go to ground the player can see, e.g. not to a floor the cutaway has hidden.</summary>
        public void UseDestinationFilter(Func<Vector3, bool> isAllowed)
        {
            _isDestinationAllowed = isAllowed ?? throw new ArgumentNullException(nameof(isAllowed));
        }

        /// <summary>Handlers are asked in the order they were added; the first that handles a click wins.</summary>
        public void AddHandler(IPointerCommandHandler handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            _handlers.Add(handler);
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }

            if (_input.WasCycleFormationPressedThisFrame)
            {
                _order.Formation = _cycle.Next();
            }

            if (_input.WasCommandPressedThisFrame && _selection.Selected.Count > 0)
            {
                TryOrderCommand();
            }
        }

        private void TryOrderCommand()
        {
            Ray ray = _camera.ScreenPointToRay(_input.PointerScreenPosition.ToScreenPoint());
            bool isDoubleClick = _doubleClick.Register(_input.PointerScreenPosition, Time.unscaledTime);
            if (!TryHandle(ray))
            {
                // The first click already queued this waypoint; queuing it twice would add a stop.
                if (!(isDoubleClick && _input.IsQueueModifierHeld))
                {
                    TryOrderMove(ray);
                }
            }

            if (isDoubleClick)
            {
                JogSelected();
            }
        }

        private bool TryHandle(Ray ray)
        {
            foreach (IPointerCommandHandler handler in _handlers)
            {
                if (handler.TryHandle(ray, _selection.Selected))
                {
                    return true;
                }
            }

            return false;
        }

        private void JogSelected()
        {
            // Raised first so the units are on their feet when the jog starts: a low posture would override it.
            JogOrdered?.Invoke();
            foreach (ISelectable unit in _selection.Selected)
            {
                unit.Orders.Jog();
            }
        }

        private void TryOrderMove(Ray ray)
        {
            if (!TryFindGroundPoint(ray, out Vector3 destination))
            {
                return;
            }

            UnitsMoveOrdered?.Invoke(_selection.Selected);
            if (_input.IsQueueModifierHeld)
            {
                _order.QueueMove(_selection.Selected, destination.ToNumerics());
            }
            else
            {
                _order.Move(_selection.Selected, destination.ToNumerics());
            }

            MoveOrdered?.Invoke(destination);
        }

        private bool TryFindGroundPoint(Ray ray, out Vector3 point)
        {
            point = default;
            if (!Physics.Raycast(ray, out RaycastHit hit))
            {
                return false;
            }

            if (!NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, MaxNavMeshSnapDistance, NavMesh.AllAreas))
            {
                return false;
            }

            point = navHit.position;
            return _isDestinationAllowed(point);
        }
    }
}

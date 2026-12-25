using System;
using Stilargo.Core.Fog;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Fog
{
    /// <summary>Hides this object's renderers whenever its position is not currently visible.</summary>
    public sealed class FogHideable : MonoBehaviour
    {
        private IFogView _grid;
        private Renderer[] _renderers;
        private Transform _transform;

        /// <summary>Whether the fog shows this object now.</summary>
        public bool IsShown { get; private set; }

        public void Construct(IFogView grid)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (_grid != null)
            {
                throw new InvalidOperationException($"{nameof(FogHideable)} is already constructed.");
            }

            _grid = grid;
            CacheComponents();
            if (isActiveAndEnabled)
            {
                _grid.Refreshed += UpdateVisibility;
            }

            UpdateVisibility();
        }

        private void Awake()
        {
            CacheComponents();
        }

        // Construct can run before Awake when the bootstrapper wires scene objects, so both paths cache.
        private void CacheComponents()
        {
            if (_renderers != null)
            {
                return;
            }

            _transform = transform;
            // The hidden ground ring must stay hidden, so the fog never switches it back on.
            _renderers = Array.FindAll(GetComponentsInChildren<Renderer>(true), renderer => !GroundRing.IsRing(renderer));
        }

        private void OnEnable()
        {
            if (_grid == null)
            {
                return;
            }

            _grid.Refreshed += UpdateVisibility;
            UpdateVisibility();
        }

        private void OnDisable()
        {
            if (_grid == null)
            {
                return;
            }

            _grid.Refreshed -= UpdateVisibility;
        }

        private void UpdateVisibility()
        {
            Vector3 position = _transform.position;
            IsShown = _grid.IsVisible(new WorldPoint(position.x, position.y, position.z));
            foreach (Renderer childRenderer in _renderers)
            {
                childRenderer.enabled = IsShown;
            }
        }
    }
}

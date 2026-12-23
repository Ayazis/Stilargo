using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// One box of an outer wall (a wall stretch, a sill or a lintel) that can be cut down to a low stub when it faces
    /// the camera. Cutting scales the box from its bottom; a box wholly above the cut is hidden.
    /// </summary>
    public sealed class CutawayWall : ICutawayPart
    {
        private readonly Transform _part;
        private readonly Collider _collider;
        private Renderer[] _renderers;
        private DecalProjector[] _stains;
        private readonly List<(GameObject Full, GameObject Cut)> _sections = new List<(GameObject, GameObject)>();
        private readonly List<GameObject> _onFullHeight = new List<GameObject>();
        private readonly float _bottom;
        private readonly float _top;

        public CutawayWall(GameObject part, int floor, Facing outward)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            _part = part.transform;
            _collider = part.GetComponent<Collider>();
            Floor = floor;
            Outward = outward;
            float halfHeight = _part.localScale.y * 0.5f;
            _bottom = _part.position.y - halfHeight;
            _top = _part.position.y + halfHeight;
        }

        internal void AddSection(GameObject full, GameObject cut)
        {
            _sections.Add((full, cut));
        }

        /// <summary>A stain or the like that would hang in the air once the wall is cut.</summary>
        internal void AddOnFullHeight(GameObject part)
        {
            _onFullHeight.Add(part);
        }

        public int Floor { get; }

        public Facing Outward { get; }

        /// <summary>Hides the box, for walls of floors above the one viewed.</summary>
        public void Hide()
        {
            SetVisible(false);
        }

        /// <summary>Shows the box at full height.</summary>
        public void Restore()
        {
            Resize(_top);
        }

        /// <summary>Lowers the box's top to <paramref name="cutHeight"/> (world height), hiding it when nothing is left.</summary>
        public void Cut(float cutHeight)
        {
            Resize(Mathf.Min(_top, cutHeight));
        }

        private void Resize(float top)
        {
            bool isVisible = top > _bottom;
            SetVisible(isVisible);
            if (!isVisible)
            {
                return;
            }

            foreach (var section in _sections)
            {
                section.Full.SetActive(top >= _top);
                section.Cut.SetActive(top < _top);
            }

            foreach (GameObject part in _onFullHeight)
            {
                part.SetActive(top >= _top);
            }

            Vector3 scale = _part.localScale;
            _part.localScale = new Vector3(scale.x, top - _bottom, scale.z);
            Vector3 position = _part.position;
            _part.position = new Vector3(position.x, (_bottom + top) * 0.5f, position.z);
        }

        private void SetVisible(bool isVisible)
        {
            if (_renderers == null)
            {
                _renderers = _part.GetComponentsInChildren<Renderer>(true);
                _stains = _part.GetComponentsInChildren<DecalProjector>(true);
            }

            foreach (Renderer renderer in _renderers)
            {
                renderer.enabled = isVisible;
            }

            foreach (DecalProjector stain in _stains)
            {
                stain.enabled = isVisible;
            }

            _collider.enabled = isVisible;
        }
    }
}
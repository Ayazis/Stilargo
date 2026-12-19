using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// One box of an outer wall (a wall stretch, a sill or a lintel) that can be cut down to a low stub when it faces
    /// the camera. Cutting scales the box from its bottom; a box wholly above the cut is hidden.
    /// </summary>
    public sealed class CutawayWall : ICutawayPart
    {
        private readonly Transform _part;
        private readonly Renderer _renderer;
        private readonly Collider _collider;
        private readonly float _bottom;
        private readonly float _top;

        public CutawayWall(GameObject part, int floor, Facing outward)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            _part = part.transform;
            _renderer = part.GetComponent<Renderer>();
            _collider = part.GetComponent<Collider>();
            Floor = floor;
            Outward = outward;
            float halfHeight = _part.localScale.y * 0.5f;
            _bottom = _part.position.y - halfHeight;
            _top = _part.position.y + halfHeight;
        }

        public int Floor { get; }

        public Facing Outward { get; }

        /// <summary>Hides the box, for walls of floors above the one viewed.</summary>
        public void Hide()
        {
            _renderer.enabled = false;
            _collider.enabled = false;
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
            _renderer.enabled = isVisible;
            _collider.enabled = isVisible;
            if (!isVisible)
            {
                return;
            }

            Vector3 scale = _part.localScale;
            _part.localScale = new Vector3(scale.x, top - _bottom, scale.z);
            Vector3 position = _part.position;
            _part.position = new Vector3(position.x, (_bottom + top) * 0.5f, position.z);
        }
    }
}

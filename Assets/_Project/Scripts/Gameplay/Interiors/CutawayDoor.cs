using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// An outside door, or the planks over a window, cut down with the wall it hangs in, so the doorway reads as a stub too and a barricade stays
    /// in sight. The door is squashed from the floor up; its NavMesh obstacle is not part of what is squashed.
    /// </summary>
    public sealed class CutawayDoor : ICutawayPart
    {
        private readonly Transform _visual;
        private readonly float _heightMetres;

        public CutawayDoor(Transform visual, int floor, Facing outward, float heightMetres)
        {
            _visual = visual != null ? visual : throw new ArgumentNullException(nameof(visual));
            _heightMetres = heightMetres > 0f ? heightMetres : throw new ArgumentOutOfRangeException(nameof(heightMetres));
            Floor = floor;
            Outward = outward;
        }

        public int Floor { get; }

        public Facing Outward { get; }

        public void Hide()
        {
            _visual.gameObject.SetActive(false);
        }

        public void Restore()
        {
            Squash(1f);
        }

        public void Cut(float cutHeight)
        {
            Squash(Mathf.Clamp01((cutHeight - _visual.position.y) / _heightMetres));
        }

        private void Squash(float share)
        {
            _visual.gameObject.SetActive(share > 0f);
            _visual.localScale = new Vector3(1f, Mathf.Max(share, Mathf.Epsilon), 1f);
        }
    }
}

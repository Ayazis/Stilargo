using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    public sealed class CutawayWindow : ICutawayPart
    {
        private readonly GameObject _window;
        private readonly float _head;

        public CutawayWindow(GameObject window, int floor, Facing outward, float head)
        {
            _window = window != null ? window : throw new ArgumentNullException(nameof(window));
            Floor = floor;
            Outward = outward;
            _head = head;
        }

        public int Floor { get; }
        public Facing Outward { get; }

        public void Hide()
        {
            _window.SetActive(false);
        }

        public void Restore()
        {
            _window.SetActive(true);
        }

        public void Cut(float cutHeight)
        {
            _window.SetActive(cutHeight >= _head);
        }
    }
}

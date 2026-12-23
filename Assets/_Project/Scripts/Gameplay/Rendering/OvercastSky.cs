using System;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>A scanned grey sky and the light it gives open ground as it is, so it can be set to any brightness in lux.</summary>
    [Serializable]
    public sealed class OvercastSky
    {
        [SerializeField] private Cubemap _image;
        [SerializeField] private float _lux;

        public Cubemap Image => _image;

        /// <summary>Lux on flat open ground at a multiplier of 1.</summary>
        public float Lux => _lux;

        public bool IsComplete => _image != null && _lux > 0f;

        public void Assign(Cubemap image, float lux)
        {
            _image = image;
            _lux = lux;
        }
    }
}

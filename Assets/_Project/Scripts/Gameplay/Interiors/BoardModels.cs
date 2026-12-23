using System;
using System.Linq;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The floor models for one place in a strip of boards: whole ones, and ones that have rotted through.</summary>
    [Serializable]
    public sealed class BoardModels
    {
        [SerializeField] private GameObject[] _whole = Array.Empty<GameObject>();

        // In the order of FloorHoleShape.All.
        [SerializeField] private GameObject[] _holed = Array.Empty<GameObject>();

        public GameObject[] Whole => _whole;

        public GameObject[] Holed => _holed;

        public bool IsAssigned => _whole.Length > 0 && _holed.Length == FloorHoleShape.All.Count
            && _whole.Concat(_holed).All(model => model != null);
    }
}

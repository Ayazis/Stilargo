using System;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The prefabs for searchable furniture and its loot, assigned by <c>Stilargo → Build World Prefab</c>. A size with
    /// no model keeps its plain box.
    /// </summary>
    [Serializable]
    public sealed class FurnitureModels
    {
        [SerializeField] private Entry[] _pieces = Array.Empty<Entry>();
        [SerializeField] private GameObject _pack;
        [SerializeField] private GameObject _key;
        [SerializeField] private GameObject _cash;
        [SerializeField] private GameObject _rifle;
        [SerializeField] private Material _floor;

        public GameObject Pack => _pack;

        public GameObject Key => _key;

        public GameObject Cash => _cash;

        public GameObject Rifle => _rifle;

        /// <summary>The start house's floor boards; null keeps the plain colour.</summary>
        public Material Floor => _floor;

        public GameObject Find(FurnitureHeight height, int lengthCells)
        {
            foreach (Entry entry in _pieces)
            {
                if (entry.Height == height && entry.LengthCells == lengthCells)
                {
                    return entry.Prefab;
                }
            }

            return null;
        }

        [Serializable]
        private struct Entry
        {
            [SerializeField] private FurnitureHeight _height;
            [SerializeField] private int _lengthCells;
            [SerializeField] private GameObject _prefab;

            public FurnitureHeight Height => _height;

            public int LengthCells => _lengthCells;

            public GameObject Prefab => _prefab;
        }
    }
}

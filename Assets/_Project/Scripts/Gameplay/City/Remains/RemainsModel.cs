using System;
using UnityEngine;

namespace Stilargo.Gameplay.City.Remains
{
    /// <summary>
    /// One model of the <see cref="RemainsCatalogue"/>: its name and the room it takes up. Its prefab, standing on its origin,
    /// is only loaded when something is placed, so models that lie nowhere cost no memory.
    /// </summary>
    [Serializable]
    public sealed class RemainsModel
    {
        /// <summary>The folder inside a Resources folder that holds the prefabs, each named after its model.</summary>
        public const string ResourceFolder = "Remains";

        [SerializeField] private string _id;
        [SerializeField] private Bounds _bounds;

        private GameObject _prefab;

        public RemainsModel(string id, Bounds bounds)
        {
            _id = id;
            _bounds = bounds;
        }

        /// <summary>The name <c>Remains.json</c> uses.</summary>
        public string Id => _id;

        /// <summary>In metres, in the model's own space.</summary>
        public Bounds Bounds => _bounds;

        public GameObject Prefab
        {
            get
            {
                if (_prefab == null)
                {
                    _prefab = Resources.Load<GameObject>($"{ResourceFolder}/{_id}");
                }

                return _prefab != null ? _prefab : throw new InvalidOperationException($"Remains model '{_id}' has no prefab. Run Stilargo → Rebuild Remains.");
            }
        }
    }
}

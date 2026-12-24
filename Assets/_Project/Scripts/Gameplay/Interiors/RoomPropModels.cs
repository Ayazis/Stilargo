using System;
using Stilargo.Gameplay.City.Remains;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The prefabs of the props in <c>RoomDressing.json</c>, by id, assigned by <c>Stilargo → Rebuild Room Props</c>, and
    /// the two finds that lie loose in the house.
    /// </summary>
    [Serializable]
    public sealed class RoomPropModels
    {
        [SerializeField] private Entry[] _props = Array.Empty<Entry>();
        [SerializeField] private GameObject _loosePlanks;
        [SerializeField] private GameObject _toolbox;

        private RemainsCatalogue _remains;

        /// <summary>A pile of planks to fortify a door with; null keeps the plain pack.</summary>
        public GameObject LoosePlanks => _loosePlanks;

        /// <summary>The find of a room without furniture; null keeps the plain pack.</summary>
        public GameObject Toolbox => _toolbox;

        public bool HasAny => _props.Length > 0;

        /// <summary>Lets <c>RoomDressing.json</c> also use the props that lie about the town.</summary>
        public void ExtendWith(RemainsCatalogue remains)
        {
            _remains = remains != null ? remains : throw new ArgumentNullException(nameof(remains));
        }

        public GameObject Find(string id)
        {
            foreach (Entry entry in _props)
            {
                if (entry.Id == id)
                {
                    return entry.Prefab;
                }
            }

            if (_remains != null && _remains.TryFind(id, out RemainsModel model))
            {
                return model.Prefab;
            }

            throw new InvalidOperationException($"RoomDressing.json asks for prop '{id}', which has no model. Fix the id or run Stilargo → Rebuild Room Props, or Rebuild Remains.");
        }

        [Serializable]
        private struct Entry
        {
            [SerializeField] private string _id;
            [SerializeField] private GameObject _prefab;

            public string Id => _id;

            public GameObject Prefab => _prefab;
        }
    }
}

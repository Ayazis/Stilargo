using System;
using System.Linq;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The floor board models. Boards run east–west in strips that begin, continue and end; the staggered ends of
    /// neighbours interlock, so no seam runs across the floor.
    /// </summary>
    [Serializable]
    public sealed class FloorBoards
    {
        [SerializeField] private GameObject[] _start = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _middle = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _finish = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _single = Array.Empty<GameObject>();

        public bool IsAssigned => new[] { _start, _middle, _finish, _single }.All(models => models.Length > 0 && models.All(model => model != null));

        /// <summary>The model for one place in a strip of <paramref name="count"/>, counted from the west.</summary>
        public GameObject Pick(int index, int count, int pattern)
        {
            GameObject[] models = count == 1 ? _single : index == 0 ? _start : index == count - 1 ? _finish : _middle;
            return models[pattern % models.Length];
        }
    }
}

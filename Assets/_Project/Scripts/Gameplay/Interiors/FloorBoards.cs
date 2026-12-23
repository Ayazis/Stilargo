using System;
using System.Linq;
using Stilargo.Core.Interiors.Layout;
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
        [SerializeField] private BoardModels _start = new BoardModels();
        [SerializeField] private BoardModels _middle = new BoardModels();
        [SerializeField] private BoardModels _finish = new BoardModels();
        [SerializeField] private BoardModels _single = new BoardModels();

        public bool IsAssigned => new[] { _start, _middle, _finish, _single }.All(models => models.IsAssigned);

        /// <summary>The whole model for one place in a strip of <paramref name="count"/>, counted from the west.</summary>
        public GameObject Pick(int index, int count, int pattern)
        {
            GameObject[] models = At(index, count).Whole;
            return models[pattern % models.Length];
        }

        /// <summary>The model with a hole of this shape for one place in a strip.</summary>
        public GameObject PickHoled(int index, int count, FloorHoleShape hole)
        {
            return At(index, count).Holed[hole.Index];
        }

        private BoardModels At(int index, int count)
        {
            return count == 1 ? _single : index == 0 ? _start : index == count - 1 ? _finish : _middle;
        }
    }
}

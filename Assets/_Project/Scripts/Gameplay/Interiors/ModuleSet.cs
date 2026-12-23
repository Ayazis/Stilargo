using System;
using System.Linq;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// One kind of wall part (a pier, a stub, a stone band) in every length the wall is filled with: 2, 1.5, 1 and
    /// 0.5 m, with one or more variants of each.
    /// </summary>
    [Serializable]
    public sealed class ModuleSet
    {
        [SerializeField] private GameObject[] _fourCells = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _threeCells = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _twoCells = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] _oneCell = Array.Empty<GameObject>();

        public bool IsAssigned => Lengths.All(models => models.Length > 0 && models.All(model => model != null));

        private GameObject[][] Lengths => new[] { _oneCell, _twoCells, _threeCells, _fourCells };

        public GameObject Pick(int cells, int pattern)
        {
            GameObject[][] lengths = Lengths;
            if (cells < 1 || cells > lengths.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(cells), cells, $"Wall parts are 1 to {lengths.Length} cells long.");
            }

            GameObject[] models = lengths[cells - 1];
            return models[pattern % models.Length];
        }
    }
}

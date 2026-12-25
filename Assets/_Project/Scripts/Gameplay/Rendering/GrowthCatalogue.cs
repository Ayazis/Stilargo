using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// The climbers and grasses that are drawn in batches, by name. Written by <c>Stilargo → Rebuild Growth</c> into a
    /// Resources folder, so a new plant never touches the shared <c>World.prefab</c>.
    /// </summary>
    public sealed class GrowthCatalogue : ScriptableObject
    {
        public const string ResourceName = "GrowthCatalogue";

        [SerializeField] private PlantKind[] _kinds = Array.Empty<PlantKind>();
        [SerializeField] private Texture2D _duckweed;
        [SerializeField] private Material _fallingLeaf;
        [SerializeField] private Material _moth;
        [SerializeField] private Material _feathers;

        /// <summary>Rafts of duckweed from above, with holes; repeats without a seam.</summary>
        public Texture2D Duckweed => _duckweed;

        public static GrowthCatalogue Load()
        {
            var catalogue = Resources.Load<GrowthCatalogue>(ResourceName);
            return catalogue != null ? catalogue : throw new InvalidOperationException($"There is no {ResourceName}. Run Stilargo → Rebuild Growth.");
        }

        public Material FallingLeaf => _fallingLeaf;

        public Material Moth => _moth;

        public Material Feathers => _feathers;

        public PlantKind Find(string plantName)
        {
            return _kinds.FirstOrDefault(kind => kind.Name == plantName)
                ?? throw new InvalidOperationException($"'{plantName}' is not in the {ResourceName}. Run Stilargo → Rebuild Growth.");
        }

        /// <summary>The looks of what moves in the air; only the editor's asset builder calls this.</summary>
        public void Colour(Material fallingLeaf, Material moth, Material feathers)
        {
            _fallingLeaf = fallingLeaf;
            _moth = moth;
            _feathers = feathers;
        }

        /// <summary>Replaces the whole catalogue; only the editor's asset builder calls this.</summary>
        public void Fill(IEnumerable<PlantKind> kinds, Texture2D duckweed)
        {
            _kinds = (kinds ?? throw new ArgumentNullException(nameof(kinds))).ToArray();
            _duckweed = duckweed != null ? duckweed : throw new ArgumentNullException(nameof(duckweed));
        }
    }
}

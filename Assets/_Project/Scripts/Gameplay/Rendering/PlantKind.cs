using System;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>One plant model drawn in batches: its mesh per distance, its materials, and from where each mesh is used.</summary>
    [Serializable]
    public sealed class PlantKind
    {
        [SerializeField] private string _name;
        [SerializeField] private Mesh[] _levels = Array.Empty<Mesh>();
        [SerializeField] private Material[] _materials = Array.Empty<Material>();

        public PlantKind(string name, Mesh[] levels, Material[] materials)
        {
            _name = name;
            _levels = levels ?? throw new ArgumentNullException(nameof(levels));
            _materials = materials ?? throw new ArgumentNullException(nameof(materials));
        }

        public string Name => _name;

        /// <summary>From full detail to coarsest.</summary>
        public Mesh[] Levels => _levels;

        /// <summary>One per sub-mesh; every level has the same sub-meshes.</summary>
        public Material[] Materials => _materials;
    }
}

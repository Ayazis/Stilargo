using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Gives one building model its own colours: each material whose name matches a tint slot is swapped for a copy in
    /// that building's tint. Buildings with the same tint share the copy, so the original materials stay untouched.
    /// </summary>
    public sealed class BuildingTinter
    {
        private readonly BuildingVariationSettings _settings;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly TintedMaterials _tinted = new TintedMaterials();

        public BuildingTinter(BuildingVariationSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Tint(GameObject model, int seed)
        {
            if (!_settings.IsEnabled)
            {
                return;
            }

            model.GetComponentsInChildren(_renderers);
            foreach (Renderer renderer in _renderers)
            {
                TintMaterials(renderer, seed);
            }
        }

        private void TintMaterials(Renderer renderer, int seed)
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (TintedMaterials.CanTint(materials[i]) && _settings.TryTintFor(materials[i].name, seed, out LinearColor tint))
                {
                    materials[i] = _tinted.Multiplied(materials[i], new Color(tint.R, tint.G, tint.B));
                }
            }

            renderer.sharedMaterials = materials;
        }
    }
}

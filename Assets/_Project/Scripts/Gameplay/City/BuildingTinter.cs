using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Gives one building model its own colours: each material whose name matches a tint slot has its base colour
    /// multiplied by that building's tint, through a property block so the shared materials stay untouched.
    /// </summary>
    public sealed class BuildingTinter
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly BuildingVariationSettings _settings;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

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
                Material material = materials[i];
                if (material == null || !material.HasProperty(BaseColorId) || !_settings.TryTintFor(material.name, seed, out LinearColor tint))
                {
                    continue;
                }

                Color baseColor = material.GetColor(BaseColorId);
                renderer.GetPropertyBlock(_block, i);
                _block.SetColor(BaseColorId, new Color(baseColor.r * tint.R, baseColor.g * tint.G, baseColor.b * tint.B, baseColor.a));
                renderer.SetPropertyBlock(_block, i);
            }
        }
    }
}

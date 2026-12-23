using System;
using System.Collections.Generic;

namespace Stilargo.Core.Rendering
{
    /// <summary>The quality presets the graphics menu offers, in menu order, and the one a new player starts with.</summary>
    public sealed class GraphicsPresets
    {
        private const float DefaultRenderScalePercent = 67f;
        private const string FallbackName = "High";

        private readonly List<GraphicsPreset> _presets;

        public GraphicsPresets(IReadOnlyList<GraphicsPreset> presets, string defaultName)
            : this(presets, defaultName, MeshDetail.Default)
        {
        }

        public GraphicsPresets(IReadOnlyList<GraphicsPreset> presets, string defaultName, MeshDetail meshDetail)
        {
            if (presets == null || presets.Count == 0)
            {
                throw new ArgumentException("List at least one graphics preset.", nameof(presets));
            }

            MeshDetail = meshDetail ?? throw new ArgumentNullException(nameof(meshDetail));
            _presets = new List<GraphicsPreset>(presets);
            RequireUniqueNames();
            Default = Find(defaultName);
        }

        /// <summary>DLSS at the "Quality" render scale with every effect on, used until <c>Graphics.json</c> is loaded.</summary>
        public static GraphicsPresets Fallback { get; } = new GraphicsPresets(
            new[]
            {
                new GraphicsPreset(FallbackName, new GraphicsQuality(
                    new UpscalingChoice(Upscaler.Dlss, DefaultRenderScalePercent), GraphicsEffects.All, ShadowQuality.High))
            },
            FallbackName);

        public IReadOnlyList<GraphicsPreset> All => _presets;

        public GraphicsPreset Default { get; }

        /// <summary>How coarse distant models may get; the same for every preset, relative to its render scale.</summary>
        public MeshDetail MeshDetail { get; }

        public bool Contains(string name)
        {
            return _presets.Exists(preset => preset.Name == name);
        }

        public GraphicsPreset Find(string name)
        {
            GraphicsPreset preset = _presets.Find(candidate => candidate.Name == name);
            if (preset == null)
            {
                throw new ArgumentException($"There is no graphics preset named '{name}'.", nameof(name));
            }

            return preset;
        }

        /// <summary>The preset after the named one in menu order, wrapping round; the first for a custom choice.</summary>
        public GraphicsPreset After(string name)
        {
            int index = _presets.FindIndex(preset => preset.Name == name);
            return _presets[(index + 1) % _presets.Count];
        }

        private void RequireUniqueNames()
        {
            var names = new HashSet<string>();
            foreach (GraphicsPreset preset in _presets)
            {
                if (!names.Add(preset.Name))
                {
                    throw new ArgumentException($"Graphics preset '{preset.Name}' is listed twice.");
                }
            }
        }
    }
}

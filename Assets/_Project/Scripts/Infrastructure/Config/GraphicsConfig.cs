using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// The shape of <c>Graphics.json</c>: the graphics menu's quality presets, in menu order, and the one a new player
    /// starts with. The player's own choices are saved elsewhere (<see cref="GraphicsChoicesFile"/>).
    /// </summary>
    [Serializable]
    public sealed class GraphicsConfig
    {
        public const string FileName = "Graphics.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string defaultPresetName = string.Empty;
        [SerializeField] private float meshDetailErrorPixels = MeshDetail.DefaultErrorPixels;
        [SerializeField] private List<GraphicsPresetConfig> presets = new List<GraphicsPresetConfig>();

        public static GraphicsPresets Load()
        {
            return ConfigFile.Read<GraphicsConfig>(FileName).ToPresets();
        }

        public GraphicsPresets ToPresets()
        {
            try
            {
                return new GraphicsPresets(presets.ConvertAll(preset => preset.ToPreset()), defaultPresetName, new MeshDetail(meshDetailErrorPixels));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}

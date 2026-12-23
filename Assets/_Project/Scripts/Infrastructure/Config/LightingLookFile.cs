using System;
using System.IO;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// Saves the look tuned in the lighting menu to <c>LightingLook.json</c> in the player's own AppData folder
    /// (<see cref="Application.persistentDataPath"/>). It is shaped like one preset of <c>Lighting.json</c>, so a look
    /// worth shipping can be copied there.
    /// </summary>
    public sealed class LightingLookFile : ILightingLookStore
    {
        public const string FileName = "LightingLook.json";

        private readonly string _path;

        public LightingLookFile() : this(Path.Combine(Application.persistentDataPath, FileName))
        {
        }

        public LightingLookFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Give the path of the lighting look file.", nameof(path));
            }

            _path = path;
        }

        public bool TryLoad(out LightingPreset look)
        {
            look = null;
            if (!File.Exists(_path))
            {
                return false;
            }

            var saved = new LightingPresetEntry();
            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(_path), saved);
                look = saved.ToPreset();
                return true;
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"The saved lighting at '{_path}' is invalid ({exception.Message}). Delete the file to start from the defaults.", exception);
            }
        }

        public void Save(LightingPreset look)
        {
            string json = JsonUtility.ToJson(LightingPresetEntry.From(look), true);
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            File.WriteAllText(_path, json);
        }

        public void Forget()
        {
            File.Delete(_path);
        }
    }
}

using System;
using System.IO;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// Saves the player's graphics choices to <c>GraphicsChoices.json</c> in their own AppData folder
    /// (<see cref="Application.persistentDataPath"/>), so each player and dev keeps their own settings and
    /// <c>Graphics.json</c> stays the shipped default.
    /// </summary>
    public sealed class GraphicsChoicesFile : IGraphicsChoicesStore
    {
        public const string FileName = "GraphicsChoices.json";

        private readonly string _path;

        public GraphicsChoicesFile() : this(Path.Combine(Application.persistentDataPath, FileName))
        {
        }

        public GraphicsChoicesFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Give the path of the graphics choices file.", nameof(path));
            }

            _path = path;
        }

        public bool TryLoad(out GraphicsChoices choices)
        {
            choices = null;
            if (!File.Exists(_path))
            {
                return false;
            }

            var saved = new GraphicsChoicesConfig();
            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(_path), saved);
                choices = saved.ToChoices();
                return true;
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"The saved graphics settings at '{_path}' are invalid ({exception.Message}). Delete the file to start from the defaults.", exception);
            }
        }

        public void Save(GraphicsChoices choices)
        {
            string json = JsonUtility.ToJson(GraphicsChoicesConfig.From(choices), true);
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            File.WriteAllText(_path, json);
        }
    }
}

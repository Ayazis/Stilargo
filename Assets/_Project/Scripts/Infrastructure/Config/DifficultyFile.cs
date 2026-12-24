using System;
using System.IO;
using Stilargo.Core.Difficulties;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// Saves the name of the player's difficulty to <c>DifficultyChoice.txt</c> in their own AppData folder
    /// (<see cref="Application.persistentDataPath"/>); <c>Difficulty.json</c> says what the names mean.
    /// </summary>
    public sealed class DifficultyFile : IDifficultyStore
    {
        public const string FileName = "DifficultyChoice.txt";

        private readonly string _path;

        public DifficultyFile() : this(Path.Combine(Application.persistentDataPath, FileName))
        {
        }

        public DifficultyFile(string path)
        {
            _path = string.IsNullOrWhiteSpace(path) ? throw new ArgumentException("Give the path of the difficulty file.", nameof(path)) : path;
        }

        public bool TryLoad(out string name)
        {
            name = File.Exists(_path) ? File.ReadAllText(_path).Trim() : null;
            return name != null;
        }

        public void Save(string name)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            File.WriteAllText(_path, name);
        }
    }
}

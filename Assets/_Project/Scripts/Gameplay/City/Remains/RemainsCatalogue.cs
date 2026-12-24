using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Stilargo.Gameplay.City.Remains
{
    /// <summary>
    /// Every post-apocalyptic prop the town can be strewn with, by name. Written by <c>Stilargo → Rebuild Remains</c> into
    /// a Resources folder, so adding a model never touches the shared <c>World.prefab</c>.
    /// </summary>
    public sealed class RemainsCatalogue : ScriptableObject
    {
        public const string ResourceName = "RemainsCatalogue";

        [SerializeField] private RemainsModel[] _models = Array.Empty<RemainsModel>();

        public IReadOnlyList<RemainsModel> Models => _models;

        public static RemainsCatalogue Load()
        {
            var catalogue = Resources.Load<RemainsCatalogue>(ResourceName);
            if (catalogue == null)
            {
                throw new InvalidOperationException($"There is no {ResourceName}. Run Stilargo → Rebuild Remains.");
            }

            return catalogue;
        }

        public RemainsModel Find(string id)
        {
            return TryFind(id, out RemainsModel model)
                ? model
                : throw new InvalidOperationException($"'{id}' is not in the {ResourceName}. Use one of: {string.Join(", ", _models.Select(known => known.Id))}.");
        }

        public bool TryFind(string id, out RemainsModel model)
        {
            model = _models.FirstOrDefault(known => known.Id == id);
            return model != null;
        }

        /// <summary>Replaces the whole catalogue; only the editor's asset builder calls this.</summary>
        public void Fill(IEnumerable<RemainsModel> models)
        {
            _models = (models ?? throw new ArgumentNullException(nameof(models))).ToArray();
        }
    }
}

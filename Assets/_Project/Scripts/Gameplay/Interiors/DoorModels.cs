using System;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The prefabs for the start house's doors, assigned by <c>Stilargo → Build World Prefab</c>. A doorway with no
    /// model for its side and width keeps the grey-box door.
    /// </summary>
    [Serializable]
    public sealed class DoorModels
    {
        [SerializeField] private Entry[] _doors = Array.Empty<Entry>();

        public GameObject Find(WallPiece doorway)
        {
            if (doorway == null)
            {
                throw new ArgumentNullException(nameof(doorway));
            }

            DoorwaySide side = doorway.IsExterior ? DoorwaySide.Outside : DoorwaySide.Inside;
            foreach (Entry entry in _doors)
            {
                if (entry.Side == side && entry.WidthCells == doorway.Line.Length)
                {
                    return entry.Prefab;
                }
            }

            return null;
        }

        [Serializable]
        private struct Entry
        {
            [SerializeField] private DoorwaySide _side;
            [SerializeField] private int _widthCells;
            [SerializeField] private GameObject _prefab;

            public DoorwaySide Side => _side;

            public int WidthCells => _widthCells;

            public GameObject Prefab => _prefab;
        }
    }
}

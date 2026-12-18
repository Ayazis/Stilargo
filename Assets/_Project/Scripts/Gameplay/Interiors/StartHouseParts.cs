using System;
using System.Collections.Generic;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The built start house, grouped for the cutaway: everything belonging to each level (a floor's inner walls, stairs and
    /// furniture with the slab it stands on; the top level is the roof), and, kept apart, the outer wall boxes that
    /// the cutaway shows, cuts down or hides itself.
    /// </summary>
    public sealed class StartHouseParts
    {
        private readonly List<GameObject>[] _levels;
        private readonly List<CutawayWall> _outerWalls = new List<CutawayWall>();

        public StartHouseParts(int floorCount, Transform root)
        {
            Root = root != null ? root : throw new ArgumentNullException(nameof(root));
            if (floorCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(floorCount), floorCount, "A house has at least one floor.");
            }

            _levels = new List<GameObject>[floorCount + 1];
            for (int level = 0; level < _levels.Length; level++)
            {
                _levels[level] = new List<GameObject>();
            }
        }

        private readonly Dictionary<FurniturePiece, FurnitureRig> _furniture = new Dictionary<FurniturePiece, FurnitureRig>();

        /// <summary>The object every part of the house hangs under.</summary>
        public Transform Root { get; }

        public int FloorCount => _levels.Length - 1;

        public IReadOnlyList<CutawayWall> OuterWalls => _outerWalls;

        public void Add(int level, GameObject part)
        {
            _levels[level].Add(part ?? throw new ArgumentNullException(nameof(part)));
        }

        public void AddFurniture(FurniturePiece piece, FurnitureRig rig)
        {
            _furniture.Add(piece, rig);
        }

        public bool TryGetFurniture(FurniturePiece piece, out FurnitureRig rig)
        {
            return _furniture.TryGetValue(piece, out rig);
        }

        public void AddOuterWall(CutawayWall wall)
        {
            _outerWalls.Add(wall ?? throw new ArgumentNullException(nameof(wall)));
        }

        /// <summary>Shows levels up to <paramref name="highestShown"/> and hides the rest (renderers and colliders, so clicks reach the floor below).</summary>
        public void ShowUpTo(int highestShown)
        {
            for (int level = 0; level < _levels.Length; level++)
            {
                bool isShown = level <= highestShown;
                foreach (GameObject part in _levels[level])
                {
                    foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.enabled = isShown;
                    }

                    foreach (Collider collider in part.GetComponentsInChildren<Collider>(true))
                    {
                        collider.enabled = isShown;
                    }
                }
            }
        }
    }
}

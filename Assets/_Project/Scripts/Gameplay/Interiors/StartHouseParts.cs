using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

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
        private readonly List<ICutawayPart> _outerWalls = new List<ICutawayPart>();
        private readonly List<(int Floor, Light Light, float Intensity)> _lights = new List<(int, Light, float)>();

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
        private readonly Dictionary<WallPiece, GameObject> _windows = new Dictionary<WallPiece, GameObject>();
        private readonly Dictionary<WallPiece, DoorView> _doors = new Dictionary<WallPiece, DoorView>();

        /// <summary>Where the walls and upper floors are broken open.</summary>
        public HouseHoles Holes { get; } = new HouseHoles();

        /// <summary>The object every part of the house hangs under.</summary>
        public Transform Root { get; }

        public int FloorCount => _levels.Length - 1;

        public IReadOnlyList<ICutawayPart> OuterWalls => _outerWalls;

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

        public void AddWindow(WallPiece opening, GameObject model)
        {
            _windows.Add(opening, model != null ? model : throw new ArgumentNullException(nameof(model)));
        }

        /// <summary>The model hanging in an outside window; false when the window is a bare opening.</summary>
        public bool TryGetWindow(WallPiece opening, out GameObject model)
        {
            return _windows.TryGetValue(opening, out model);
        }

        /// <summary>A door leaf belongs to its floor's level for the cutaway, like the walls around it.</summary>
        public void AddDoor(WallPiece doorway, DoorView door)
        {
            _doors.Add(doorway, door != null ? door : throw new ArgumentNullException(nameof(door)));
        }

        /// <summary>Whether the doorway is one of this house.</summary>
        public bool HasDoorIn(WallPiece doorway)
        {
            return _doors.ContainsKey(doorway);
        }

        /// <summary>The leaf hanging in a doorway.</summary>
        public DoorView DoorIn(WallPiece doorway)
        {
            return _doors[doorway];
        }

        /// <summary>Lets every door leaf show the door that hangs in its doorway; doors of other houses are left alone.</summary>
        public void BindDoors(HouseDoors doors)
        {
            foreach (Door door in (doors ?? throw new ArgumentNullException(nameof(doors))).All.Where(door => HasDoorIn(door.Doorway)))
            {
                _doors[door.Doorway].Bind(door, doors.Settings);
            }
        }

        public void AddOuterWall(ICutawayPart wall)
        {
            _outerWalls.Add(wall ?? throw new ArgumentNullException(nameof(wall)));
        }

        /// <summary>A light that only shines while its floor is the viewed one; it casts no shadows, so it would shine through floors.</summary>
        public void AddLight(int floor, Light light)
        {
            if (light == null)
            {
                throw new ArgumentNullException(nameof(light));
            }

            _lights.Add((floor, light, light.intensity));
            light.enabled = false;
        }

        /// <summary>Turns the house's own lights down to a share of how bright they were added.</summary>
        public void DimLights(float share)
        {
            foreach ((_, Light light, float intensity) in _lights)
            {
                light.intensity = intensity * share;
            }
        }

        /// <summary>Shows levels up to <paramref name="highestShown"/> and hides the rest (what is drawn, and colliders, so clicks reach the floor below).</summary>
        public void ShowUpTo(int highestShown)
        {
            foreach ((int floor, Light light, _) in _lights)
            {
                light.enabled = floor == highestShown;
            }

            for (int level = 0; level < _levels.Length; level++)
            {
                bool isShown = level <= highestShown;
                foreach (GameObject part in _levels[level])
                {
                    foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.enabled = isShown;
                    }

                    foreach (DecalProjector stain in part.GetComponentsInChildren<DecalProjector>(true))
                    {
                        stain.enabled = isShown;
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

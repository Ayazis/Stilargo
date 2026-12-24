using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The shadow of a house that the cutaway has opened up. What the cutaway takes away no longer keeps the moon and the
    /// street lamps out, so invisible boxes throw the shadow of the outer walls and the ceiling of the storey in view.
    /// Windows and open outside doors still let light through.
    /// </summary>
    internal sealed class HouseShade
    {
        // Thin enough to stay inside the real walls, so no visible face falls into its shadow.
        private const float ThicknessMetres = 0.04f;
        private const float Half = 0.5f;

        private readonly StartHouse _house;
        private readonly StartHouseLook _look;
        private readonly Material _material;
        private readonly List<GameObject> _storeys = new List<GameObject>();
        private readonly List<(Door Door, GameObject Box)> _doorways = new List<(Door, GameObject)>();

        public HouseShade(StartHouse house, StartHouseLook look)
        {
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _look = look ?? throw new ArgumentNullException(nameof(look));
            _material = LitMaterial.Create("Shade", Color.gray, 0f);
        }

        public HouseShade Build(HouseDoors doors)
        {
            Dictionary<WallPiece, Door> doorIn = (doors ?? throw new ArgumentNullException(nameof(doors))).All.ToDictionary(door => door.Doorway);
            foreach (FloorLayout floor in _house.Layout.Floors)
            {
                var storey = new GameObject("Shade");
                storey.transform.SetParent(_house.Parts.Root, false);
                storey.SetActive(false);
                _storeys.Add(storey);
                AddCeiling(floor.Index, storey.transform);
                foreach (WallPiece wall in floor.Walls.Where(wall => wall.IsExterior))
                {
                    AddWall(wall, floor.Index, doorIn);
                }
            }

            return this;
        }

        /// <param name="viewedFloor">The storey the cutaway opens up; negative while the house is whole and shades itself.</param>
        public void Show(int viewedFloor)
        {
            for (int floor = 0; floor < _storeys.Count; floor++)
            {
                _storeys[floor].SetActive(floor == viewedFloor);
            }

            foreach ((Door door, GameObject box) in _doorways)
            {
                box.SetActive(door.IsShut);
            }
        }

        private void AddCeiling(int floor, Transform storey)
        {
            Vector3 from = _house.Frame.Corner(default, floor + 1);
            Vector3 to = _house.Frame.Corner(new GridPosition(_house.Layout.WidthCells, _house.Layout.DepthCells), floor + 1);
            AddBox(storey, (from + to) * Half, new Vector3(to.x - from.x, ThicknessMetres, to.z - from.z));
        }

        private void AddWall(WallPiece wall, int floor, IReadOnlyDictionary<WallPiece, Door> doorIn)
        {
            float ceiling = _house.Frame.StoreyHeightMetres;
            switch (wall.Kind)
            {
                case WallPieceKind.Window:
                    AddStretch(wall, floor, (0f, _look.WindowSillMetres));
                    AddStretch(wall, floor, (_look.WindowTopMetres(floor), ceiling));
                    return;
                case WallPieceKind.Door:
                    AddStretch(wall, floor, (_look.DoorTopMetres, ceiling));
                    if (doorIn.TryGetValue(wall, out Door door))
                    {
                        _doorways.Add((door, AddStretch(wall, floor, (0f, _look.DoorTopMetres))));
                    }

                    return;
                default:
                    AddStretch(wall, floor, (0f, ceiling));
                    return;
            }
        }

        private GameObject AddStretch(WallPiece wall, int floor, (float From, float To) heights)
        {
            Vector3 start = _house.Frame.Corner(wall.Line.Start, floor);
            Vector3 end = _house.Frame.Corner(wall.Line.End, floor);
            Vector3 middle = ((start + end) * Half) + (Vector3.up * ((heights.From + heights.To) * Half));
            var size = new Vector3(Mathf.Abs(end.x - start.x) + ThicknessMetres, heights.To - heights.From, Mathf.Abs(end.z - start.z) + ThicknessMetres);
            return AddBox(_storeys[floor].transform, middle, size);
        }

        private GameObject AddBox(Transform storey, Vector3 middle, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(storey, false);
            box.transform.position = middle;
            box.transform.localScale = size;
            Renderer renderer = box.GetComponent<Renderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            return box;
        }
    }
}

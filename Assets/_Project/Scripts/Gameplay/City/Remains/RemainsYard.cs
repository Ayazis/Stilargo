using System;
using System.Linq;
using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.City.Remains
{
    /// <summary>
    /// For photo tours: every model of the catalogue in rows, largest first, on a plain grey floor just south of the map, so
    /// each can be judged by itself in the game's own light. It logs where each one stands, for a tour's poses.
    /// </summary>
    public sealed class RemainsYard
    {
        private const float WidthMetres = 60f;
        private const float GapMetres = 1.2f;
        private const float MarginMetres = 6f;
        private const float FromMapMetres = 30f;
        private const float FloorThicknessMetres = 0.1f;
        private const float FloorSmoothness = 0.15f;
        private static readonly Color FloorColour = new Color(0.3f, 0.29f, 0.27f);

        private readonly RemainsCatalogue _catalogue;
        private readonly RemainsSpawner _spawner;

        public RemainsYard(RemainsCatalogue catalogue, RemainsSpawner spawner)
        {
            _catalogue = catalogue != null ? catalogue : throw new ArgumentNullException(nameof(catalogue));
            _spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));
        }

        public void LayOut(Transform parent)
        {
            float x = 0f;
            float z = -FromMapMetres;
            float rowDepth = 0f;
            foreach (RemainsModel model in _catalogue.Models.OrderByDescending(model => Footprint(model)))
            {
                Vector3 size = model.Bounds.size;
                if (x > 0f && x + size.x > WidthMetres)
                {
                    x = 0f;
                    z -= rowDepth + GapMetres;
                    rowDepth = 0f;
                }

                Vector3 centre = model.Bounds.center;
                var middle = new Vector3(x + (size.x * 0.5f), 0f, z - (size.z * 0.5f));
                _spawner.Stand(model, middle - new Vector3(centre.x, 0f, centre.z), 0f);
                Debug.Log(FormattableString.Invariant($"[PhotoTour] remains {model.Id}: east {middle.x:0.0}, north {middle.z:0.0}, size {size.x:0.00} x {size.y:0.00} x {size.z:0.00} m"));
                x += size.x + GapMetres;
                rowDepth = Mathf.Max(rowDepth, size.z);
            }

            LayFloor(parent, z - rowDepth);
        }

        private static float Footprint(RemainsModel model)
        {
            return model.Bounds.size.x * model.Bounds.size.z;
        }

        private static void LayFloor(Transform parent, float southZ)
        {
            float north = MarginMetres - FromMapMetres;
            float south = southZ - MarginMetres;
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Remains Yard Floor";
            floor.transform.SetParent(parent, false);
            floor.transform.position = new Vector3(WidthMetres * 0.5f, -FloorThicknessMetres * 0.5f, (north + south) * 0.5f);
            floor.transform.localScale = new Vector3(WidthMetres + (2f * MarginMetres), FloorThicknessMetres, north - south);
            floor.GetComponent<Renderer>().sharedMaterial = LitMaterial.Create("RemainsYardFloor", FloorColour, FloorSmoothness);
        }
    }
}

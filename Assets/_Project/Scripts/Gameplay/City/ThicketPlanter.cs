using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Grows thickets on open ground: shrubs shoulder to shoulder, stretched to a height nobody looks over. Units walk
    /// round them. Those that would stand on a road, a building or the canal are left out.
    /// </summary>
    internal sealed class ThicketPlanter
    {
        private const float ShrubSpacingMetres = 1.1f;
        private const float FullTurnDegrees = 360f;

        // Neighbours differ a little in size, or the row looks stamped.
        private const float SizeSpread = 0.18f;
        private const int Seed = 5;

        private readonly CityLayout _layout;
        private readonly Func<Plot, bool> _isWater;

        public ThicketPlanter(CityLayout layout, Func<Plot, bool> isWater)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _isWater = isWater ?? throw new ArgumentNullException(nameof(isWater));
        }

        public IReadOnlyList<GroundRect> Plant(IEnumerable<GroundRect> thickets, float heightMetres, (GameObject Shrub, PropFactory Props) with)
        {
            var random = new System.Random(Seed);
            float shrubHeight = HeightOf(with.Shrub);
            List<GroundRect> planted = thickets.Where(IsOpenGround).ToList();
            foreach (GroundRect thicket in planted)
            {
                Grow(thicket, heightMetres / shrubHeight, with, random);
                var middle = new Vector3((thicket.MinX + thicket.MaxX) / 2f, 0f, (thicket.MinZ + thicket.MaxZ) / 2f);
                with.Props.Obstacle(middle, new Vector3(thicket.Width, heightMetres, thicket.Depth));
            }

            return planted;
        }

        private static void Grow(GroundRect thicket, float scale, (GameObject Shrub, PropFactory Props) with, System.Random random)
        {
            int columns = Mathf.Max(1, Mathf.RoundToInt(thicket.Width / ShrubSpacingMetres));
            int rows = Mathf.Max(1, Mathf.RoundToInt(thicket.Depth / ShrubSpacingMetres));
            for (int column = 0; column < columns; column++)
            {
                for (int row = 0; row < rows; row++)
                {
                    var foot = new Vector3(
                        thicket.MinX + (thicket.Width * (column + 0.5f) / columns),
                        0f,
                        thicket.MinZ + (thicket.Depth * (row + 0.5f) / rows));
                    GameObject shrub = with.Props.Model(with.Shrub, foot, Quaternion.Euler(0f, (float)random.NextDouble() * FullTurnDegrees, 0f));
                    shrub.transform.localScale *= scale * (1f + ((float)random.NextDouble() * SizeSpread));
                }
            }
        }

        private bool IsOpenGround(GroundRect thicket)
        {
            float cell = _layout.CellSize;
            var area = new GridRect(
                new GridPosition(Mathf.FloorToInt(thicket.MinX / cell), Mathf.FloorToInt(thicket.MinZ / cell)),
                Mathf.CeilToInt(thicket.MaxX / cell) - Mathf.FloorToInt(thicket.MinX / cell),
                Mathf.CeilToInt(thicket.MaxZ / cell) - Mathf.FloorToInt(thicket.MinZ / cell));
            return area.Cells().All(position => _layout.IsInside(position) && !_layout.IsRoad(position))
                && !_layout.Plots.Any(plot => (plot.HasBuilding || _isWater(plot)) && plot.Area.Overlaps(area));
        }

        private static float HeightOf(GameObject prefab)
        {
            return prefab.GetComponentsInChildren<Renderer>(true).Max(part => part.bounds.max.y) - prefab.transform.position.y;
        }
    }
}

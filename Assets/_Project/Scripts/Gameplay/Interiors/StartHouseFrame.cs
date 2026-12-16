using System;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Places the start house's layout grid in the world: layout cell (0, 0) at <see cref="Origin"/>, X east, Y north,
    /// one storey per floor. Floor surfaces sit a little above the ground so the ground floor does not flicker against
    /// the ground it stands on.
    /// </summary>
    public sealed class StartHouseFrame
    {
        private const float GroundLiftMetres = 0.05f;
        private const float Half = 0.5f;

        private readonly StartHouseSettings _settings;

        public StartHouseFrame(Vector3 origin, StartHouseSettings settings)
        {
            Origin = origin;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>The house's south-west corner on the ground.</summary>
        public Vector3 Origin { get; }

        public float CellMetres => _settings.CellMetres;

        public float StoreyHeightMetres => _settings.StoreyHeightMetres;

        public Vector3 Centre => Origin + new Vector3(_settings.WidthMetres * Half, 0f, _settings.DepthMetres * Half);

        /// <summary>Height of a floor's walking surface; level <see cref="StartHouseSettings.Storeys"/> is the roof.</summary>
        public float LevelHeight(int level)
        {
            return Origin.y + GroundLiftMetres + (level * _settings.StoreyHeightMetres);
        }

        /// <summary>A grid corner on a floor's surface.</summary>
        public Vector3 Corner(GridPosition corner, int floor)
        {
            return new Vector3(Origin.x + (corner.X * CellMetres), LevelHeight(floor), Origin.z + (corner.Y * CellMetres));
        }

        /// <summary>The middle of a layout cell on a floor's surface.</summary>
        public Vector3 CellCentre(GridPosition cell, int floor)
        {
            return Corner(cell, floor) + new Vector3(CellMetres * Half, 0f, CellMetres * Half);
        }

        /// <summary>The layout cell under a world point. Points beyond the walls stay outside the grid.</summary>
        public GridPosition CellOf(Vector3 point)
        {
            Vector3 local = point - Origin;
            return new GridPosition(Mathf.FloorToInt(local.x / CellMetres), Mathf.FloorToInt(local.z / CellMetres));
        }

        /// <summary>The middle of a rectangle of cells on a floor's surface.</summary>
        public Vector3 AreaCentre(GridRect area, int floor)
        {
            return Corner(area.Min, floor) + new Vector3(area.Width * CellMetres * Half, 0f, area.Height * CellMetres * Half);
        }

        /// <summary>True when a world point is inside the house's walls (at any height).</summary>
        public bool Contains(Vector3 point)
        {
            return point.x >= Origin.x && point.x <= Origin.x + _settings.WidthMetres
                && point.z >= Origin.z && point.z <= Origin.z + _settings.DepthMetres;
        }

        /// <summary>The floor a world point is on, from its height.</summary>
        public int FloorOf(Vector3 point)
        {
            return CutawayView.FloorAt(point.y - LevelHeight(0), _settings.StoreyHeightMetres, _settings.Storeys);
        }
    }
}

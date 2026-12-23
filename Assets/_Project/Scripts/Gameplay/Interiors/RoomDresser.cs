using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.City;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Stands the planned props in the built start house and hangs soft daylight in its windows. A solid prop gets an
    /// invisible box that units walk round; the model itself is only looked at.
    /// </summary>
    public sealed class RoomDresser
    {
        private const float Half = 0.5f;
        private const float WindowGapMetres = 0.05f;
        private const string FootprintName = "Prop footprint";

        private readonly RoomPropModels _models;
        private readonly StartHouseFrame _frame;
        private readonly StartHouseParts _parts;

        public RoomDresser(RoomPropModels models, StartHouseFrame frame, StartHouseParts parts)
        {
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _frame = frame ?? throw new ArgumentNullException(nameof(frame));
            _parts = parts ?? throw new ArgumentNullException(nameof(parts));
        }

        public void Stand(IEnumerable<DressingPiece> pieces)
        {
            if (!_models.HasAny)
            {
                return;
            }

            foreach (DressingPiece piece in pieces ?? throw new ArgumentNullException(nameof(pieces)))
            {
                Vector3 foot = _frame.Corner(default, piece.Floor) + new Vector3(piece.EastMetres, 0f, piece.NorthMetres);
                Quaternion rotation = FacingRotation.Of(piece.Front);
                GameObject model = UnityEngine.Object.Instantiate(_models.Find(piece.Prop.Id), foot, rotation, _parts.Root);
                _parts.Add(piece.Floor, PropFactory.IgnoredByNavigation(model));
                if (piece.Prop.IsSolid)
                {
                    _parts.Add(piece.Floor, Footprint(piece.Prop, foot, rotation));
                }
            }
        }

        public void LightWindows(InteriorLayout layout, StartHouseLook look, WindowGlow glow)
        {
            if (layout == null || look == null || glow == null)
            {
                throw new ArgumentNullException(layout == null ? nameof(layout) : look == null ? nameof(look) : nameof(glow));
            }

            if (!glow.IsOn)
            {
                return;
            }

            foreach (FloorLayout floor in layout.Floors)
            {
                foreach (WallPiece window in floor.Walls.Where(wall => wall.IsExterior && wall.Kind == WallPieceKind.Window))
                {
                    _parts.AddLight(floor.Index, WindowLight(window, floor.Index, (look, glow)));
                }
            }
        }

        // The NavMesh collects render meshes, so the box keeps its renderer and only stops drawing.
        private GameObject Footprint(PropSpec prop, Vector3 foot, Quaternion rotation)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = FootprintName;
            box.transform.SetParent(_parts.Root, false);
            box.transform.SetPositionAndRotation(foot + (Vector3.up * (prop.HeightMetres * Half)), rotation);
            box.transform.localScale = new Vector3(prop.WidthMetres, prop.HeightMetres, prop.DepthMetres);
            StartHouseShell.KeepForNavigation(box);
            return box;
        }

        private Light WindowLight(WallPiece window, int floor, (StartHouseLook Look, WindowGlow Glow) site)
        {
            Vector3 inward = -StartHouseFrame.DirectionOf(window.Outward);
            float sill = site.Look.WindowSillMetres;
            float top = site.Look.WindowTopMetres(floor);
            Vector3 middle = Vector3.Lerp(_frame.Corner(window.Line.Start, floor), _frame.Corner(window.Line.End, floor), Half);
            var holder = new GameObject("Window light");
            holder.transform.SetParent(_parts.Root, false);
            holder.transform.SetPositionAndRotation(
                middle + (inward * ((site.Look.WallThicknessMetres * Half) + WindowGapMetres)) + (Vector3.up * ((sill + top) * Half)),
                Quaternion.LookRotation(inward));
            return SoftLight.AddTo(holder, new Vector2(window.Line.Length * _frame.CellMetres, top - sill), site.Glow);
        }
    }
}

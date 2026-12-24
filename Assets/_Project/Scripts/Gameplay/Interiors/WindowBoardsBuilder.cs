using System;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Units;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Hangs planks inside a ground-floor window: the outside door's boards squeezed into the opening when there is a
    /// model of that width, else plain ones. The cutaway cuts them down with the wall, so they stay in sight.
    /// </summary>
    public sealed class WindowBoardsBuilder
    {
        private const float Half = 0.5f;

        private readonly StartHouseLook _look;
        private readonly DoorModels _models;
        private readonly Material _planks;

        public WindowBoardsBuilder(StartHouseLook look, DoorModels models)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _planks = new StartHouseMaterials(look).TallFurniture;
        }

        public WindowBoards Build(HouseWindow window, StartHouse house)
        {
            WallPiece opening = window.Opening;
            float width = opening.Line.Length * house.Frame.CellMetres;
            float top = _look.WindowTopMetres(window.Floor);
            float height = top - _look.WindowSillMetres;

            var root = new GameObject("Window boards").transform;
            root.SetParent(house.Parts.Root, false);
            Vector3 along = opening.Line.Axis == WallAxis.AlongX ? Vector3.right : Vector3.forward;
            root.SetPositionAndRotation(window.Spot.Centre.ToUnity(), Quaternion.LookRotation(along));
            house.Parts.AddOuterWall(new CutawayDoor(root, window.Floor, opening.Outward, top));

            Vector3 middle = Vector3.up * (_look.WindowSillMetres + (height * Half));
            Transform pane = GreyBox.Create("Pane", root, middle, new Vector3(_look.WallThicknessMetres, height, width), _planks);
            pane.GetComponent<Renderer>().forceRenderingOff = true;
            return new WindowBoards(window, Boards(window, root, (width, height)), pane.gameObject);
        }

        private IBoardsLook Boards(HouseWindow window, Transform root, (float Width, float Height) opening)
        {
            var holder = new GameObject("Boards").transform;
            holder.SetParent(root, false);
            holder.localPosition = Vector3.up * _look.WindowSillMetres;
            Vector3 inward = -window.Spot.Across.ToUnity();
            GameObject model = _models.Find(window.Opening);
            if (model == null)
            {
                float inside = Mathf.Sign(Vector3.Dot(inward, root.right)) * _look.WallThicknessMetres * Half;
                return new GreyBoxPlanks(holder, opening, inside, _planks);
            }

            holder.localScale = new Vector3(1f, opening.Height / _look.DoorTopMetres, 1f);
            DoorRig rig = DoorRig.Hang(model, holder, inward);
            rig.KeepOnlyBoards();
            return rig;
        }
    }
}

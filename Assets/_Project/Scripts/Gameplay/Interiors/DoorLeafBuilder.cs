using System;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Units;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Builds the door for one doorway: the authored double door when there is a model for the doorway's side and
    /// width, otherwise a grey-box leaf on a hinge with planks across the inside for a barricade. Either way the root
    /// carries the obstacle that closes the doorway on the NavMesh, and everything drawn hangs under one Visual child.
    /// </summary>
    public sealed class DoorLeafBuilder
    {
        private const float Half = 0.5f;
        private const float LeafThicknessMetres = 0.05f;
        private const float LeafGapMetres = 0.03f;
        private const float ObstacleDepthExtraMetres = 0.3f;

        private readonly StartHouseLook _look;
        private readonly StartHouseMaterials _materials;
        private readonly StartHouseFrame _frame;
        private DoorModels _models = new DoorModels();

        public DoorLeafBuilder(StartHouseLook look, StartHouseMaterials materials, StartHouseFrame frame)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
            _materials = materials ?? throw new ArgumentNullException(nameof(materials));
            _frame = frame ?? throw new ArgumentNullException(nameof(frame));
        }

        /// <summary>Hangs these models where there is one for a doorway.</summary>
        public DoorLeafBuilder WithModels(DoorModels models)
        {
            _models = models ?? throw new ArgumentNullException(nameof(models));
            return this;
        }

        // The models are built for the shipped door height and wall thickness; other sizes keep the grey box.
        private bool FitsModels => Mathf.Approximately(_look.DoorTopMetres, StartHouseLook.DefaultDoorTopMetres)
            && Mathf.Approximately(_look.WallThicknessMetres, StartHouseLook.DefaultWallThicknessMetres);

        public DoorView Build(WallPiece doorway, int floor, Transform parent)
        {
            DoorSpot spot = _frame.SpotOf(doorway, floor);
            Vector3 along = doorway.Line.Axis == WallAxis.AlongX ? Vector3.right : Vector3.forward;
            Vector3 across = spot.Across.ToUnity();
            Vector3 inward = doorway.IsExterior ? -across : across;
            float width = doorway.Line.Length * _frame.CellMetres;
            float height = _look.DoorTopMetres;

            var root = new GameObject("Door");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(spot.Centre.ToUnity(), Quaternion.LookRotation(along));
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            GameObject model = FitsModels ? _models.Find(doorway) : null;
            IDoorLook look = model != null
                ? DoorRig.Hang(model, visual, inward)
                : new GreyBoxDoorLook(BuildLeaf(visual, width, height), Planks(visual, (width, height), inward).Root,
                    Vector3.SignedAngle(along, inward, Vector3.up));
            NavMeshObstacle obstacle = AddObstacle(root, width, height);
            DoorView view = root.AddComponent<DoorView>();
            view.Construct(look, visual, obstacle);
            return view;
        }

        // In the root's frame the doorway runs along local +Z from -width/2 to +width/2; the hinge sits at its start.
        private Transform BuildLeaf(Transform root, float width, float height)
        {
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root, false);
            hinge.localPosition = new Vector3(0f, 0f, -width * Half);
            float leafWidth = width - (LeafGapMetres + LeafGapMetres);
            float leafHeight = height - LeafGapMetres;
            GreyBox.Create("Leaf", hinge, new Vector3(0f, leafHeight * Half, LeafGapMetres + (leafWidth * Half)),
                new Vector3(LeafThicknessMetres, leafHeight, leafWidth), _materials.LowFurniture);
            return hinge;
        }

        private GreyBoxPlanks Planks(Transform root, (float Width, float Height) opening, Vector3 inward)
        {
            float side = Vector3.Dot(inward, root.right) > 0f ? 1f : -1f;
            return new GreyBoxPlanks(root, opening, side * _look.WallThicknessMetres * Half, _materials.TallFurniture);
        }

        private NavMeshObstacle AddObstacle(GameObject root, float width, float height)
        {
            NavMeshObstacle obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(_look.WallThicknessMetres + ObstacleDepthExtraMetres, height, width);
            obstacle.center = new Vector3(0f, height * Half, 0f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            return obstacle;
        }
    }
}

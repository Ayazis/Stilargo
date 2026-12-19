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
        private const float PlankThicknessMetres = 0.05f;
        private const float PlankHeightMetres = 0.18f;
        private const float PlankOverhangMetres = 0.2f;
        private const float PlankTiltDegrees = 7f;
        private const float ObstacleDepthExtraMetres = 0.3f;
        private static readonly float[] PlankHeightShares = { 0.2f, 0.5f, 0.8f };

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
                ? HangModel(model, visual, inward)
                : new GreyBoxDoorLook(BuildLeaf(visual, width, height), BuildBarricade(visual, width, height, inward),
                    Vector3.SignedAngle(along, inward, Vector3.up));
            NavMeshObstacle obstacle = AddObstacle(root, width, height);
            DoorView view = root.AddComponent<DoorView>();
            view.Construct(look, visual, obstacle);
            return view;
        }

        // Turned so the model's inside socket points into the room; its doorway then runs along the wall by itself.
        private static DoorRig HangModel(GameObject prefab, Transform visual, Vector3 inward)
        {
            GameObject model = UnityEngine.Object.Instantiate(prefab, visual);
            var rig = model.GetComponent<DoorRig>();
            if (rig == null)
            {
                throw new InvalidOperationException($"Door model {prefab.name} has no {nameof(DoorRig)}; rebuild it with Stilargo → Build World Prefab.");
            }

            model.transform.localPosition = Vector3.zero;
            float yaw = Vector3.SignedAngle(rig.LocalInside, inward, Vector3.up);
            model.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return rig;
        }

        // In the root's frame the doorway runs along local +Z from -width/2 to +width/2; the hinge sits at its start.
        private Transform BuildLeaf(Transform root, float width, float height)
        {
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root, false);
            hinge.localPosition = new Vector3(0f, 0f, -width * Half);
            float leafWidth = width - (LeafGapMetres + LeafGapMetres);
            float leafHeight = height - LeafGapMetres;
            Box("Leaf", hinge, new Vector3(0f, leafHeight * Half, LeafGapMetres + (leafWidth * Half)),
                new Vector3(LeafThicknessMetres, leafHeight, leafWidth), _materials.LowFurniture);
            return hinge;
        }

        private GameObject BuildBarricade(Transform root, float width, float height, Vector3 inward)
        {
            var barricade = new GameObject("Barricade");
            barricade.transform.SetParent(root, false);
            float side = Vector3.Dot(inward, root.right) > 0f ? 1f : -1f;
            float offset = side * ((_look.WallThicknessMetres * Half) + PlankThicknessMetres);
            for (int plank = 0; plank < PlankHeightShares.Length; plank++)
            {
                float tilt = plank % 2 == 0 ? PlankTiltDegrees : -PlankTiltDegrees;
                Transform board = Box("Plank", barricade.transform, new Vector3(offset, height * PlankHeightShares[plank], 0f),
                    new Vector3(PlankThicknessMetres, PlankHeightMetres, width + PlankOverhangMetres), _materials.TallFurniture);
                board.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            }

            return barricade;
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

        // No collider: a door must not catch clicks meant for the floor, and the NavMesh is cut by the obstacle instead.
        // Destroyed at once, since the editor's NavMesh check builds the house outside play mode.
        private static Transform Box(string name, Transform parent, Vector3 localCentre, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localCentre;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box.transform;
        }
    }
}

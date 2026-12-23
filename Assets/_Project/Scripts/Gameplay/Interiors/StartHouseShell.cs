using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.City;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Fits the Blender-built wall, floor, window, stair and roof models to the start house's generated boxes.</summary>
    [Serializable]
    public sealed class StartHouseShell
    {
        private const float Half = 0.5f;
        private const float RoofWidthMetres = 18f;
        private const float RoofDepthMetres = 14f;
        private const float WindowWidthMetres = 1.5f;
        private const float GroundWindowHeightMetres = 1.9f;
        private const float UpperWindowHeightMetres = 1.4f;
        private const float WindowHeightToleranceMetres = 0.02f;
        private const float WallModelMetres = 3.3f;
        private const float FloorDepthMetres = 0.2f;
        private const float StairModelHeight = 3.5f;
        private const float TallWallMetres = 2f;
        private const float CutHeight = 0.6f;
        private const float BoardRun = 3f;
        private const float BoardSpan = 2f;
        private const float StairRun = 5f;
        private const float StairWidth = 2f;
        private const float WallFootMetres = 2f;
        private const int IvyOneIn = 4;

        // Where the roof model has fallen in; the walls below it have stood in the rain. Goes with StartHouseRoof.fbx.
        private static readonly RoofOpening FallenRoof = new RoofOpening(new[]
        {
            (1.022f, 1.029f), (0.325f, 1.029f), (0.396f, 0.395f), (1.022f, -0.029f)
        });

        [SerializeField] private GameObject _roof;
        [SerializeField] private GameObject _groundWindow;
        [SerializeField] private GameObject _upperWindow;
        [SerializeField] private GameObject _balcony;
        [SerializeField] private WornWalls _groundWall = new WornWalls();
        [SerializeField] private WornWalls _upperWall = new WornWalls();
        [SerializeField] private WornWalls _innerWall = new WornWalls();
        [SerializeField] private ModuleSet _cut = new ModuleSet();
        [SerializeField] private ModuleSet _stringCourse = new ModuleSet();
        [SerializeField] private ModuleSet _plinth = new ModuleSet();
        [SerializeField] private OpeningPanels _openings = new OpeningPanels();
        [SerializeField] private FloorBoards _boards = new FloorBoards();
        [SerializeField] private WallStains _stains = new WallStains();
        [SerializeField] private GameObject _ivy;
        [SerializeField] private GameObject _stairs;
        [SerializeField] private GameObject[] _wallFoot = Array.Empty<GameObject>();
        [SerializeField] private GameObject _wallFootCorner;

        /// <summary>The part of the house that lies open to the sky.</summary>
        public static RoofOpening OpenRoof => FallenRoof;

        /// <summary>Whether the walls are shown as models, which have the holes, instead of plain boxes.</summary>
        public bool HasWalls => _groundWall.IsAssigned && _upperWall.IsAssigned && _innerWall.IsAssigned
            && _upperWall.HasRuins && _innerWall.HasRuins && _innerWall.HasHolesInPlaster && _cut.IsAssigned && _openings.IsAssigned;

        /// <summary>Lays boards on a box of floor that covers <paramref name="cells"/> of a storey. Returns the holes in it, in layout cells.</summary>
        public IReadOnlyList<FloorArea> DressFloor(GameObject slab, (int Floor, GridRect Cells) place, FloorHolePlan holes)
        {
            var dug = new List<FloorArea>();
            if (!_boards.IsAssigned)
            {
                return dug;
            }

            KeepForNavigation(slab);
            Vector3 size = slab.transform.localScale;
            int runs = Count(size.x, BoardRun);
            int spans = Count(size.z, BoardSpan);
            Vector3 scale = new Vector3(1f / (runs * BoardRun), 1f / FloorDepthMetres, 1f / (spans * BoardSpan));

            // Blender's east comes in as Unity's west, so half a turn puts a strip's start at its west end.
            Quaternion rotation = FacingRotation.Of(Facing.South);
            for (int x = 0; x < runs; x++)
            {
                for (int z = 0; z < spans; z++)
                {
                    var position = new Vector3(Middle(x, runs), Half, Middle(z, spans));
                    FloorArea part = PartOf(place.Cells, (x, runs), (z, spans));
                    FloorHoleShape hole = holes.Dig(place.Floor, part);
                    if (hole != null)
                    {
                        dug.Add(hole.In(part));
                    }

                    int pattern = WallModule.PatternAt(slab.transform.TransformPoint(position));
                    GameObject model = hole == null ? _boards.Pick(x, runs, pattern) : _boards.PickHoled(x, runs, hole);
                    Attach(model, slab.transform, (position, rotation, scale));
                }
            }

            return dug;
        }

        private static FloorArea PartOf(GridRect cells, (int Index, int Count) east, (int Index, int Count) north)
        {
            float width = cells.Width / (float)east.Count;
            float depth = cells.Height / (float)north.Count;
            float west = cells.Min.X + (east.Index * width);
            float south = cells.Min.Y + (north.Index * depth);
            return new FloorArea((west, south), (west + width, south + depth));
        }

        public GameObject FitStairs(Transform parent, Bounds flight)
        {
            if (_stairs == null)
            {
                return null;
            }

            Vector3 position = flight.center - Vector3.up * flight.extents.y;
            // The imported flight rises westward. The walkable steps rise eastward.
            Quaternion rotation = Quaternion.LookRotation(Vector3.back);
            GameObject stairs = UnityEngine.Object.Instantiate(_stairs, position, rotation, parent);
            ScaleModel(stairs, new Vector3(flight.size.x / StairRun, flight.size.y / StairModelHeight, flight.size.z / StairWidth));
            return PropFactory.IgnoredByNavigation(stairs);
        }

        // The NavMesh collects render meshes, so the box must stay enabled even when it is invisible.
        public static void KeepForNavigation(GameObject box)
        {
            box.GetComponent<Renderer>().forceRenderingOff = true;
        }

        /// <summary>
        /// Hangs wall models of true length on a box of wall, painted for the rooms they face. Returns the stone bands
        /// over a ground-floor outer wall, which the cutaway treats as part of the storey above.
        /// </summary>
        public IReadOnlyList<GameObject> DressWall(WallStretch stretch, WallFinish finish)
        {
            var bands = new List<GameObject>();
            if (!HasWalls)
            {
                return bands;
            }

            KeepForNavigation(stretch.Box);
            var wear = new WallWearPlan(finish.Wear, OpenRoof);
            int offset = 0;
            foreach (WallRun run in RoomSides.Of(stretch.Floor, stretch.Piece))
            {
                (LayoutRoom front, LayoutRoom back) = stretch.RoomsOf(run);
                foreach (int cells in WallModules.Fill(run.Line.Length))
                {
                    var module = new WallModule(stretch, wear, (offset, cells));
                    foreach (GameObject part in DressModule(stretch, module, bands))
                    {
                        finish.Paints.Paint(part, front, back);
                    }

                    GameObject stain = _stains.Lay(stretch, module, finish.Wear);
                    if (stain != null)
                    {
                        stretch.Cutaway?.AddOnFullHeight(stain);
                    }

                    offset += cells;
                }
            }

            return bands;
        }

        // The parts that carry room paint: the wall at full height, and its stub for an outer wall that can be cut.
        private List<GameObject> DressModule(WallStretch stretch, WallModule module, List<GameObject> bands)
        {
            Transform wall = stretch.Box.transform;
            float spanMetres = wall.localScale.y;
            bool isAboveOpening = stretch.BottomMetres > 0f;
            bool isGroundFacade = stretch.IsGround && stretch.Piece.IsExterior;
            (GameObject model, float modelHeight) = WallModel(stretch, module, spanMetres);
            GameObject full = Attach(model, wall, module.Pose(modelHeight));
            var parts = new List<GameObject> { full };
            if (isGroundFacade && (spanMetres > TallWallMetres || isAboveOpening) && _stringCourse.IsAssigned)
            {
                bands.Add(AttachBand(module, wall));
            }

            if (isAboveOpening || !stretch.Piece.IsExterior)
            {
                return parts;
            }

            if (isGroundFacade && _plinth.IsAssigned)
            {
                Attach(_plinth.Pick(module.Cells, module.Pattern), full.transform, (Vector3.zero, Quaternion.identity, new Vector3(1f, modelHeight / spanMetres, 1f)));
            }

            if (_ivy != null && module.Cells == WallModules.LongestCells && module.Pattern % IvyOneIn == 0)
            {
                Attach(_ivy, full.transform, (Vector3.zero, Quaternion.identity, Vector3.one));
            }

            GameObject cut = Attach(_cut.Pick(module.Cells, module.Pattern), wall, module.Pose(CutHeight));
            if (isGroundFacade && _plinth.IsAssigned)
            {
                // The stub keeps the plinth; its own scale is already 1:1 once the wall is cut to the stub height.
                Attach(_plinth.Pick(module.Cells, module.Pattern), cut.transform, (Vector3.zero, Quaternion.identity, Vector3.one));
            }

            cut.SetActive(false);
            stretch.Cutaway?.AddSection(full, cut);
            parts.Add(cut);
            return parts;
        }

        private (GameObject Model, float HeightMetres) WallModel(WallStretch stretch, WallModule module, float spanMetres)
        {
            bool isExterior = stretch.Piece.IsExterior;
            if (stretch.BottomMetres > 0f)
            {
                if (!isExterior)
                {
                    return _openings.InnerHeader(module.Wear.Kind);
                }

                return module.Wear.Kind == WallWearKind.Ruined ? _openings.RuinedHeader() : _openings.Header(stretch.IsGround, spanMetres);
            }

            if (spanMetres <= TallWallMetres)
            {
                return _openings.Sill(stretch.IsGround);
            }

            WornWalls outer = stretch.IsGround ? _groundWall : _upperWall;
            return ((isExterior ? outer : _innerWall).Pick(module.Cells, module.Wear), WallModelMetres);
        }

        // The band closes the gap between the storeys. It hangs on the house instead of the wall, which is scaled when cut.
        private GameObject AttachBand(WallModule module, Transform wall)
        {
            Vector3 top = wall.TransformPoint(module.Foot + Vector3.up);
            GameObject band = Attach(_stringCourse.Pick(module.Cells, module.Pattern), wall.parent, (Vector3.zero, module.Rotation, new Vector3(module.Stretch, 1f, 1f)));
            band.transform.position = top;
            return band;
        }

        /// <summary>
        /// Lays soil, rubble and weeds along the outside of the walls on one side of the house, from
        /// <paramref name="from"/> to <paramref name="to"/> on the wall's outer face.
        /// </summary>
        public IReadOnlyList<GameObject> LayWallFoot(Transform parent, (Vector3 From, Vector3 To) line, Facing outward)
        {
            var strips = new List<GameObject>();
            float length = Vector3.Distance(line.From, line.To);
            if (_wallFoot.Length == 0 || length <= 0f)
            {
                return strips;
            }

            int count = Count(length, WallFootMetres);
            for (int index = 0; index < count; index++)
            {
                Vector3 foot = Vector3.Lerp(line.From, line.To, (index + Half) / count);
                GameObject model = _wallFoot[WallModule.PatternAt(foot) % _wallFoot.Length];
                strips.Add(Attach(model, parent, (foot, FacingRotation.Of(outward), new Vector3(length / (count * WallFootMetres), 1f, 1f))));
            }

            return strips;
        }

        /// <summary>Fills the ground at an outer corner, between the wall-foot strips of <paramref name="outward"/> and the side to its left.</summary>
        public GameObject LayWallFootCorner(Transform parent, Vector3 corner, Facing outward)
        {
            return _wallFootCorner == null ? null : Attach(_wallFootCorner, parent, (corner, FacingRotation.Of(outward), Vector3.one));
        }

        private static GameObject Attach(GameObject model, Transform parent, (Vector3 Position, Quaternion Rotation, Vector3 Scale) pose)
        {
            GameObject part = UnityEngine.Object.Instantiate(model, parent, false);
            part.transform.SetLocalPositionAndRotation(pose.Position, pose.Rotation);
            ScaleModel(part, pose.Scale);
            return PropFactory.IgnoredByNavigation(part);
        }

        private static int Count(float length, float module)
        {
            return Mathf.Max(1, Mathf.RoundToInt(length / module));
        }

        private static float Middle(int index, int count)
        {
            return (index + Half) / count - Half;
        }

        public GameObject FitRoof(Transform parent, Bounds slab)
        {
            if (_roof == null)
            {
                return null;
            }

            Vector3 position = slab.center + Vector3.up * slab.extents.y;
            GameObject roof = UnityEngine.Object.Instantiate(_roof, position, Quaternion.identity, parent);
            ScaleModel(roof, new Vector3(slab.size.x / RoofWidthMetres, 1f, slab.size.z / RoofDepthMetres));
            return PropFactory.IgnoredByNavigation(roof);
        }

        /// <summary>Hangs the ground-floor or upper-floor window model in an opening; the model is built at the exact opening height.</summary>
        public GameObject FitWindow(Transform parent, Bounds opening, (Facing Facing, int Floor) site)
        {
            Facing facing = site.Facing;
            bool isGround = site.Floor == 0;
            GameObject model = isGround ? _groundWindow : _upperWindow;
            if (model == null)
            {
                return null;
            }

            float modelHeight = isGround ? GroundWindowHeightMetres : UpperWindowHeightMetres;
            if (Mathf.Abs(opening.size.y - modelHeight) > WindowHeightToleranceMetres)
            {
                throw new InvalidOperationException(
                    $"The floor {site.Floor} window model is {modelHeight} m tall but StartHouse.json opens {opening.size.y} m. Rebuild the model or fix the window heights.");
            }

            Vector3 outward = StartHouseFrame.DirectionOf(facing);
            Vector3 depthAxis = DepthAxis(outward);
            float width = Vector3.Dot(opening.size, Vector3.one - Vector3.up - depthAxis);
            float wallDepth = Vector3.Dot(opening.extents, depthAxis);
            Vector3 position = opening.center + outward * wallDepth - Vector3.up * opening.extents.y;
            GameObject window = UnityEngine.Object.Instantiate(model, position, FacingRotation.Of(facing), parent);
            ScaleModel(window, new Vector3(width / WindowWidthMetres, 1f, 1f));
            return PropFactory.IgnoredByNavigation(window);
        }

        public void AddBalcony(Transform window)
        {
            Attach(_balcony, window, (Vector3.zero, Quaternion.identity, Vector3.one));
        }

        private static Vector3 DepthAxis(Vector3 outward)
        {
            return new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z));
        }

        private static void ScaleModel(GameObject model, Vector3 scale)
        {
            model.transform.localScale = Vector3.Scale(model.transform.localScale, scale);
        }
    }
}

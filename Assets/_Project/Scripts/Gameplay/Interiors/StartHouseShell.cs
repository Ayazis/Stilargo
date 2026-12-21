using System;
using Stilargo.Core.City;
using Stilargo.Gameplay.City;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Fits the House 1 kit's render-only details to the start house's generated shell.</summary>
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
        private const float PanelWidth = 2f;
        private const float PanelDepth = 0.2f;
        private const float StairModelHeight = 3.5f;
        private const float TallWallMetres = 2f;
        private const float CutHeight = 0.6f;
        private const float BoardRun = 3f;
        private const float BoardSpan = 2f;
        private const float StairRun = 5f;
        private const float StairWidth = 2f;

        [SerializeField] private GameObject _roof;
        [SerializeField] private GameObject _groundWindow;
        [SerializeField] private GameObject _upperWindow;
        [SerializeField] private GameObject _balcony;
        [SerializeField] private WallPanelSet _groundPanels = new WallPanelSet();
        [SerializeField] private WallPanelSet _upperPanels = new WallPanelSet();
        [SerializeField] private GameObject _stringCourse;
        [SerializeField] private GameObject _plinth;
        [SerializeField] private GameObject _wornBoards;
        [SerializeField] private GameObject _cut;
        [SerializeField] private GameObject _rubble;
        [SerializeField] private GameObject _ivy;
        [SerializeField] private GameObject _boards;
        [SerializeField] private GameObject _stairs;

        public void DressFloor(GameObject slab)
        {
            if (_boards == null)
            {
                return;
            }

            KeepForNavigation(slab);
            Vector3 size = slab.transform.localScale;
            int runs = Count(size.x, BoardRun);
            int spans = Count(size.z, BoardSpan);
            Vector3 scale = new Vector3(1f / (runs * BoardRun), 1f / PanelDepth, 1f / (spans * BoardSpan));
            for (int x = 0; x < runs; x++)
            {
                for (int z = 0; z < spans; z++)
                {
                    var position = new Vector3(Middle(x, runs), Half, Middle(z, spans));
                    var rotation = (x + z) % 2 == 0 ? Quaternion.identity : FacingRotation.Of(Facing.South);
                    GameObject boards = (x + 2 * z) % 3 == 0 ? _wornBoards : _boards;
                    Attach(boards, slab.transform, (position, rotation, scale));
                }
            }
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

        public void DressWall(GameObject wall, Facing facing, (int Floor, float Bottom, CutawayWall Cutaway) span)
        {
            if (!_groundPanels.IsAssigned || !_upperPanels.IsAssigned)
            {
                return;
            }

            KeepForNavigation(wall);
            Vector3 size = wall.transform.localScale;
            Vector3 axis = Vector3.Cross(Vector3.up, StartHouseFrame.DirectionOf(facing));
            int count = Count(Mathf.Abs(Vector3.Dot(size, axis)), PanelWidth);
            float depth = Mathf.Min(size.x, size.z);
            Quaternion rotation = FacingRotation.Of(facing);
            for (int index = 0; index < count; index++)
            {
                Vector3 foot = axis * Middle(index, count) - Vector3.up * Half;
                Vector3 scale = new Vector3(1f / (count * PanelWidth), 1f, 1f / depth);
                Vector3 centre = wall.transform.TransformPoint(foot);
                int pattern = Mathf.Abs(Vector3Int.RoundToInt(centre * 10f).GetHashCode() % 997);
                var placement = (foot, rotation, scale);
                DressPanel(wall.transform, placement, (pattern, span));
            }
        }

        private void DressPanel(Transform wall, (Vector3 Foot, Quaternion Rotation, Vector3 Scale) placement,
            (int Pattern, (int Floor, float Bottom, CutawayWall Cutaway) Wall) span)
        {
            var (foot, rotation, scale) = placement;
            float spanMetres = wall.localScale.y;
            bool isTall = spanMetres > TallWallMetres;
            bool isAboveOpening = span.Wall.Bottom > 0f;
            bool isGround = span.Wall.Floor == 0;
            bool isBroken = !isGround && span.Pattern % 3 == 0;
            WallPanelSet panels = isGround ? _groundPanels : _upperPanels;
            var (model, modelHeight) = isTall ? panels.Tall(span.Pattern, isBroken) : PanelOverOrUnderOpening(panels, isAboveOpening, spanMetres);
            scale.y = 1f / modelHeight;
            Transform full = Attach(model, wall, (foot, rotation, scale)).transform;
            bool isOutside = span.Wall.Cutaway != null;
            bool isGroundFacade = isGround && isOutside;
            if (isGroundFacade && (isTall || isAboveOpening))
            {
                // The band closes the gap between the storeys; it hides with its panel when the wall is cut down.
                Attach(_stringCourse, full, (Vector3.up * modelHeight, Quaternion.identity, new Vector3(1f, modelHeight / spanMetres, 1f)));
            }

            if (isAboveOpening)
            {
                return;
            }

            if (isGroundFacade)
            {
                Attach(_plinth, full, (Vector3.zero, Quaternion.identity, new Vector3(1f, modelHeight / spanMetres, 1f)));
            }

            if (isTall && !isBroken && span.Pattern % 3 != 1)
            {
                Attach(_ivy, full, (Vector3.zero, Quaternion.identity, Vector3.one));
            }

            if (span.Pattern % 5 < 2)
            {
                scale.y = 1f / spanMetres;
                Attach(_rubble, wall, (foot, rotation, scale));
            }

            if (!isOutside)
            {
                return;
            }

            scale.y = 1f / CutHeight;
            GameObject cut = Attach(_cut, wall, (foot, rotation, scale));
            if (isGroundFacade)
            {
                // The stub keeps the plinth; its own scale is already 1:1 once the wall is cut to the stub height.
                Attach(_plinth, cut.transform, (Vector3.zero, Quaternion.identity, Vector3.one));
            }

            cut.SetActive(false);
            span.Wall.Cutaway.AddSection(full.gameObject, cut);
        }

        private static (GameObject Model, float HeightMetres) PanelOverOrUnderOpening(WallPanelSet panels, bool isAbove, float spanMetres)
        {
            return isAbove ? panels.Header(spanMetres) : panels.Sill();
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

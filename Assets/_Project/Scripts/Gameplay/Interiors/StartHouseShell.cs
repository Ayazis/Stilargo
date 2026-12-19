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
        private const float WindowHeightMetres = 1.3f;
        private const float PanelWidth = 2f;
        private const float PanelDepth = 0.2f;
        private const float PierHeight = 3.5f;
        private const float SillHeight = 1f;
        private const float CutHeight = 0.6f;
        private const float BoardRun = 3f;
        private const float BoardSpan = 2f;
        private const float StairRun = 5f;
        private const float StairWidth = 2f;

        [SerializeField] private GameObject _roof;
        [SerializeField] private GameObject _window;
        [SerializeField] private GameObject _balcony;
        [SerializeField] private GameObject _pier;
        [SerializeField] private GameObject _fracture;
        [SerializeField] private GameObject _spall;
        [SerializeField] private GameObject _lintel;
        [SerializeField] private GameObject _wornBoards;
        [SerializeField] private GameObject _breach;
        [SerializeField] private GameObject _sill;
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
            ScaleModel(stairs, new Vector3(flight.size.x / StairRun, flight.size.y / PierHeight, flight.size.z / StairWidth));
            return PropFactory.IgnoredByNavigation(stairs);
        }

        // The NavMesh collects render meshes, so the box must stay enabled even when it is invisible.
        public static void KeepForNavigation(GameObject box)
        {
            box.GetComponent<Renderer>().forceRenderingOff = true;
        }

        public void DressWall(GameObject wall, Facing facing, (int Floor, float Bottom, CutawayWall Cutaway) span)
        {
            if (_pier == null)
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
            bool isTall = wall.localScale.y > SillHeight * 2f;
            bool isBroken = span.Wall.Floor > 0 && span.Pattern % 3 == 0;
            GameObject pier = isBroken ? _breach : PierFor(span.Pattern);
            GameObject shortWall = span.Wall.Bottom > 0f && span.Pattern % 2 == 0 ? _lintel : _sill;
            scale.y = 1f / (isTall ? PierHeight : SillHeight);
            Transform full = Attach(isTall ? pier : shortWall, wall, (foot, rotation, scale)).transform;
            if (span.Wall.Bottom > 0f)
            {
                return;
            }

            if (isTall && !isBroken && span.Pattern % 3 != 1)
            {
                Attach(_ivy, full, (Vector3.zero, Quaternion.identity, Vector3.one));
            }

            if (span.Pattern % 5 < 2)
            {
                scale.y = 1f / wall.localScale.y;
                Attach(_rubble, wall, (foot, rotation, scale));
            }

            if (span.Wall.Cutaway == null)
            {
                return;
            }

            scale.y = 1f / CutHeight;
            GameObject cut = Attach(_cut, wall, (foot, rotation, scale));
            cut.SetActive(false);
            span.Wall.Cutaway.AddSection(full.gameObject, cut);
        }

        private GameObject PierFor(int pattern)
        {
            if (pattern % 3 == 0)
            {
                return _fracture;
            }

            return pattern % 3 == 1 ? _pier : _spall;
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

        public GameObject FitWindow(Transform parent, Bounds opening, Facing facing)
        {
            if (_window == null)
            {
                return null;
            }

            Vector3 outward = StartHouseFrame.DirectionOf(facing);
            Vector3 depthAxis = DepthAxis(outward);
            float width = Vector3.Dot(opening.size, Vector3.one - Vector3.up - depthAxis);
            float wallDepth = Vector3.Dot(opening.extents, depthAxis);
            Vector3 position = opening.center + outward * wallDepth - Vector3.up * opening.extents.y;
            GameObject window = UnityEngine.Object.Instantiate(_window, position, FacingRotation.Of(facing), parent);
            ScaleModel(window, new Vector3(width / WindowWidthMetres, opening.size.y / WindowHeightMetres, 1f));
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

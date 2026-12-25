using System;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Rendering;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// The canal's or a pond's water as a mirror: a sheet with rippled reflections of the town, drawn by a second camera
    /// from below. Drawing the town again is the dear part, so <see cref="OpenWater"/> lets one sheet in view do it and the
    /// others borrow its picture. Simulated waves lift the sheet and bend its reflections (<see cref="Show"/>).
    /// </summary>
    public sealed class WaterMirror : MonoBehaviour
    {
        private const string MirrorCameraName = "Water mirror camera";
        private const float NearMetres = 0.1f;
        private const float PercentToShare = 0.01f;

        // Drawn before the viewer's own picture, which needs it.
        private const float BeforeViewer = -10f;

        private static readonly int MirrorMap = Shader.PropertyToID("_MirrorMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int MirrorShare = Shader.PropertyToID("_MirrorShare");
        private static readonly int RippleShare = Shader.PropertyToID("_RippleShare");
        private static readonly int CanalBand = Shader.PropertyToID("_CanalBand");
        private static readonly int WaterEnds = Shader.PropertyToID("_WaterEnds");
        private static readonly int SkyContrast = Shader.PropertyToID("_SkyContrast");
        private static readonly int WearTime = Shader.PropertyToID("_WearTime");

        private readonly Plane[] _viewEdges = new Plane[6];
        private CanalMirrorSettings _settings;
        private Camera _viewer;
        private Camera _mirror;
        private Material _material;
        private Renderer _sheet;
        private MaterialPropertyBlock _sheetValues;
        private RenderTexture _picture;
        private Mesh _sheetMesh;

        /// <summary>Whether the viewer has some of the sheet in the picture now.</summary>
        public bool IsInView()
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }

            GeometryUtility.CalculateFrustumPlanes(_viewer, _viewEdges);
            return GeometryUtility.TestPlanesAABB(_viewEdges, _sheet.bounds);
        }

        /// <param name="place">The water (x and z in metres) and how far from its banks it is shallow.</param>
        public void Construct(CanalMirrorSettings settings, Camera viewer, Material water, (Rect Area, float ShallowsMetres) place)
        {
            Rect area = place.Area;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _viewer = viewer != null ? viewer : throw new ArgumentNullException(nameof(viewer));
            _material = new Material(water != null ? water : throw new ArgumentNullException(nameof(water)));
            LinearColor color = settings.Color;
            _material.SetColor(BaseColor, new Color(color.R, color.G, color.B).gamma);
            Shader.SetGlobalFloat(MirrorShare, settings.Strength);
            Shader.SetGlobalFloat(RippleShare, settings.RippleStrength);
            // On the sheet, not the material: the shader has no material properties for these, and every water has its own.
            _sheetValues = new MaterialPropertyBlock();
            _sheetValues.SetVector(CanalBand, new Vector4(area.center.y, area.height * 0.5f, place.ShallowsMetres, settings.DuckweedShare));
            _sheetValues.SetVector(WaterEnds, new Vector2(area.xMin, area.xMax));
            _sheetValues.SetFloat(SkyContrast, settings.SkyContrast);
            _sheet = CreateSheet(area);
            Show(null);
            _mirror = CreateCamera();
        }

        /// <summary>Lets the sheet follow simulated waves, or lie flat for null.</summary>
        internal void Show(WaveField waves)
        {
            if (waves == null)
            {
                WaveField.ShowNoneOn(_sheetValues);
            }
            else
            {
                waves.ShowOn(_sheetValues);
            }

            _sheet.SetPropertyBlock(_sheetValues);
        }

        private void OnDisable()
        {
            if (_mirror != null)
            {
                _mirror.enabled = false;
            }
        }

        /// <summary>Draws the town for this frame; call after the viewer has moved, or the reflection trails behind.</summary>
        internal void DrawPicture()
        {
            Shader.SetGlobalFloat(WearTime, Time.time);
            FitPicture();
            _material.SetTexture(MirrorMap, _picture);
            MirrorView.Place(_mirror, _viewer, transform.position.y);
            _mirror.enabled = true;
        }

        internal void StopDrawing()
        {
            _mirror.enabled = false;
        }

        /// <summary>Shows what <paramref name="other"/> drew. It lies a metre higher or lower, which no ripple lets show.</summary>
        internal void BorrowPicture(WaterMirror other)
        {
            _material.SetTexture(MirrorMap, other._picture);
        }

        private void OnDestroy()
        {
            ReleasePicture();
            Destroy(_material);
            Destroy(_sheetMesh);
        }

        private Renderer CreateSheet(Rect area)
        {
            var sheet = new GameObject("Water sheet");
            sheet.transform.SetParent(transform, false);
            sheet.transform.position = new Vector3(area.center.x, transform.position.y, area.center.y);
            _sheetMesh = WaterSheetMesh.Create(area.width, area.height);
            sheet.AddComponent<MeshFilter>().sharedMesh = _sheetMesh;
            var renderer = sheet.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private Camera CreateCamera()
        {
            var holder = new GameObject(MirrorCameraName);
            holder.transform.SetParent(transform, false);
            Camera mirror = holder.AddComponent<Camera>();
            mirror.enabled = false;
            mirror.depth = _viewer.depth + BeforeViewer;
            mirror.nearClipPlane = NearMetres;
            mirror.farClipPlane = _settings.DrawDistanceMetres;
            // Map markers are not part of the town, so the water does not show them.
            mirror.cullingMask = _viewer.cullingMask & ~WorldMarkers.Mask;
            MirrorView.Simplify(mirror);
            // Another set of sun shadow maps would cost more than the whole mirror.
            MirrorView.LeaveOut(holder.GetComponent<HDAdditionalCameraData>(), FrameSettingsField.ShadowMaps);
            return mirror;
        }

        private void FitPicture()
        {
            float share = _settings.ResolutionPercent * PercentToShare;
            int width = Mathf.Max(1, Mathf.RoundToInt(_viewer.pixelWidth * share));
            int height = Mathf.Max(1, Mathf.RoundToInt(_viewer.pixelHeight * share));
            if (_picture != null && _picture.width == width && _picture.height == height)
            {
                return;
            }

            ReleasePicture();
            _picture = new RenderTexture(width, height, 24, GraphicsFormat.R16G16B16A16_SFloat)
            {
                name = "Water mirror", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            _mirror.targetTexture = _picture;
        }

        private void ReleasePicture()
        {
            if (_picture == null)
            {
                return;
            }

            _mirror.targetTexture = null;
            _picture.Release();
            Destroy(_picture);
        }
    }
}

using System;
using Stilargo.Core.Rendering;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// The canal's water as a mirror: a flat sheet with rippled reflections of the town, drawn by a second camera from
    /// below. That camera only runs while some of the sheet is in the viewer's picture.
    /// </summary>
    // After the camera rig, or the reflection would trail one frame behind.
    [DefaultExecutionOrder(1000)]
    public sealed class CanalMirror : MonoBehaviour
    {
        private const string MirrorCameraName = "Canal mirror camera";
        private const float NearMetres = 0.1f;
        private const float PercentToShare = 0.01f;

        // Drawn before the viewer's own picture, which needs it.
        private const float BeforeViewer = -10f;

        private static readonly int MirrorMap = Shader.PropertyToID("_MirrorMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int MirrorShare = Shader.PropertyToID("_MirrorShare");
        private static readonly int RippleShare = Shader.PropertyToID("_RippleShare");
        private static readonly int CanalBand = Shader.PropertyToID("_CanalBand");
        private static readonly int WearTime = Shader.PropertyToID("_WearTime");

        private readonly Plane[] _viewEdges = new Plane[6];
        private CanalMirrorSettings _settings;
        private Camera _viewer;
        private Camera _mirror;
        private Material _material;
        private Renderer _sheet;
        private RenderTexture _picture;

        /// <param name="area">The water (x and z in metres).</param>
        public void Construct(CanalMirrorSettings settings, Camera viewer, Material water, Rect area)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _viewer = viewer != null ? viewer : throw new ArgumentNullException(nameof(viewer));
            _material = new Material(water != null ? water : throw new ArgumentNullException(nameof(water)));
            LinearColor color = settings.Color;
            _material.SetColor(BaseColor, new Color(color.R, color.G, color.B).gamma);
            Shader.SetGlobalFloat(MirrorShare, settings.Strength);
            Shader.SetGlobalFloat(RippleShare, settings.RippleStrength);
            Shader.SetGlobalVector(CanalBand, new Vector4(area.center.y, area.height * 0.5f, settings.ShallowsMetres, settings.DuckweedShare));
            _sheet = CreateSheet(area);
            _mirror = CreateCamera();
        }

        private void LateUpdate()
        {
            if (_viewer == null)
            {
                return;
            }

            GeometryUtility.CalculateFrustumPlanes(_viewer, _viewEdges);
            _mirror.enabled = GeometryUtility.TestPlanesAABB(_viewEdges, _sheet.bounds);
            if (!_mirror.enabled)
            {
                return;
            }

            Shader.SetGlobalFloat(WearTime, Time.time);
            FitPicture();
            MirrorView.Place(_mirror, _viewer, transform.position.y);
        }

        private void OnDestroy()
        {
            ReleasePicture();
            Destroy(_material);
        }

        private Renderer CreateSheet(Rect area)
        {
            GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = "Canal sheet";
            Destroy(sheet.GetComponent<Collider>());
            sheet.transform.SetParent(transform, false);
            sheet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sheet.transform.position = new Vector3(area.center.x, transform.position.y, area.center.y);
            sheet.transform.localScale = new Vector3(area.width, area.height, 1f);
            var renderer = sheet.GetComponent<MeshRenderer>();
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
            mirror.cullingMask = _viewer.cullingMask;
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
                name = "Canal mirror", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            _mirror.targetTexture = _picture;
            _material.SetTexture(MirrorMap, _picture);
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

using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Turns a camera into the reflection a flat, horizontal mirror shows a viewer: the eye goes as far below the plane as
    /// the viewer's is above it and sees the reflection upside down.
    /// </summary>
    public static class MirrorView
    {
        // Keeps the plane's own edge from showing through in the reflection.
        private const float ClipMarginMetres = 0.02f;

        // What only makes sense on screen, or costs more than ripples let show. Without exposure and post processing the
        // picture holds light in nits, which the water shader adds like any glowing surface.
        private static readonly FrameSettingsField[] LeftOut =
        {
            FrameSettingsField.Postprocess, FrameSettingsField.ExposureControl, FrameSettingsField.CustomPass,
            FrameSettingsField.SSAO, FrameSettingsField.SSR, FrameSettingsField.SSGI, FrameSettingsField.ContactShadows,
            FrameSettingsField.Volumetrics, FrameSettingsField.Water, FrameSettingsField.MotionVectors,
            FrameSettingsField.Refraction, FrameSettingsField.Distortion, FrameSettingsField.SubsurfaceScattering,
            // Decals also make HDRP draw everything twice, for their depth.
            FrameSettingsField.Decals
        };

        public static void Place(Camera mirror, Camera viewer, float planeHeightMetres)
        {
            Vector3 eye = viewer.transform.position;
            Vector3 forward = viewer.transform.forward;
            mirror.transform.SetPositionAndRotation(
                new Vector3(eye.x, (2f * planeHeightMetres) - eye.y, eye.z),
                Quaternion.LookRotation(new Vector3(forward.x, -forward.y, forward.z)));
            mirror.fieldOfView = viewer.fieldOfView;
            mirror.aspect = viewer.aspect;
            mirror.ResetProjectionMatrix();
            mirror.projectionMatrix = ClippedAtPlane(mirror, planeHeightMetres);
        }

        /// <summary>Leaves out effects that only suit the viewer's own picture.</summary>
        public static void Simplify(Camera mirror)
        {
            HDAdditionalCameraData data = mirror.GetComponent<HDAdditionalCameraData>();
            if (data == null)
            {
                data = mirror.gameObject.AddComponent<HDAdditionalCameraData>();
            }

            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
            data.allowDynamicResolution = false;
            data.customRenderingSettings = true;
            foreach (FrameSettingsField effect in LeftOut)
            {
                LeaveOut(data, effect);
            }
        }

        public static void LeaveOut(HDAdditionalCameraData data, FrameSettingsField effect)
        {
            data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)effect] = true;
            data.renderingPathCustomFrameSettings.SetEnabled(effect, false);
        }

        // Everything below the plane is cut off; the near plane is tilted to lie in it.
        private static Matrix4x4 ClippedAtPlane(Camera mirror, float planeHeightMetres)
        {
            Matrix4x4 toCamera = mirror.worldToCameraMatrix;
            Vector3 point = toCamera.MultiplyPoint(Vector3.up * (planeHeightMetres + ClipMarginMetres));
            Vector3 normal = toCamera.MultiplyVector(Vector3.up).normalized;
            return mirror.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));
        }
    }
}

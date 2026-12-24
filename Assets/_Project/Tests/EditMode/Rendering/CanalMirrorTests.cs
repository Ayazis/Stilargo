using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class CanalMirrorTests
    {
        private const float Tolerance = 1e-3f;

        [Test]
        public void Water_IsNotMirroredUnlessTheFileSaysSo()
        {
            var config = new WaterConfig();
            Assert.IsFalse(config.ToSettings().CanalMirror.IsOn);

            JsonUtility.FromJsonOverwrite("{\"isCanalMirrored\": true, \"canalMirrorResolutionPercent\": 50}", config);

            Assert.IsTrue(config.ToSettings().CanalMirror.IsOn);
            Assert.AreEqual(50, config.ToSettings().CanalMirror.ResolutionPercent);
        }

        [TestCase(0, 100f)]
        [TestCase(101, 100f)]
        [TestCase(33, 0f)]
        public void Settings_OutOfRange_Throw(int resolutionPercent, float drawDistanceMetres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CanalMirrorSettings(resolutionPercent, drawDistanceMetres));
        }

        [Test]
        public void MirroredEye_LooksUpFromAsFarBelowThePlane()
        {
            UnityEngine.Camera viewer = new GameObject("Viewer").AddComponent<UnityEngine.Camera>();
            UnityEngine.Camera mirror = new GameObject("Mirror").AddComponent<UnityEngine.Camera>();
            try
            {
                viewer.transform.SetPositionAndRotation(new Vector3(3f, 9f, 4f), Quaternion.Euler(40f, 70f, 0f));

                MirrorView.Place(mirror, viewer, -1f);

                Assert.That(Vector3.Distance(mirror.transform.position, new Vector3(3f, -11f, 4f)), Is.LessThan(Tolerance));
                Vector3 forward = viewer.transform.forward;
                Assert.That(Vector3.Distance(mirror.transform.forward, new Vector3(forward.x, -forward.y, forward.z)), Is.LessThan(Tolerance));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(viewer.gameObject);
                UnityEngine.Object.DestroyImmediate(mirror.gameObject);
            }
        }

        // A point on the water must sit at the same height from the bottom of one picture as from the top of the other.
        [Test]
        public void PointOnThePlane_ShowsUpsideDownInTheMirror()
        {
            UnityEngine.Camera viewer = new GameObject("Viewer").AddComponent<UnityEngine.Camera>();
            UnityEngine.Camera mirror = new GameObject("Mirror").AddComponent<UnityEngine.Camera>();
            try
            {
                viewer.transform.SetPositionAndRotation(new Vector3(0f, 9f, 0f), Quaternion.Euler(35f, 0f, 0f));
                MirrorView.Place(mirror, viewer, 0f);
                var onWater = new Vector3(2f, 0f, 15f);

                Vector3 seen = viewer.WorldToViewportPoint(onWater);
                Vector3 mirrored = mirror.WorldToViewportPoint(onWater);

                Assert.AreEqual(seen.x, mirrored.x, Tolerance);
                Assert.AreEqual(1f - seen.y, mirrored.y, Tolerance);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(viewer.gameObject);
                UnityEngine.Object.DestroyImmediate(mirror.gameObject);
            }
        }
    }
}

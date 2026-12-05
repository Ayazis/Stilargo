using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class VisibleGroundTests
    {
        private const float Tolerance = 0.001f;
        private static readonly Vector3 Down = new Vector3(0f, -1f, 0f);

        // A camera 60 m up looking straight down; its corner rays leave at 45 degrees.
        public static CameraView LookingDown(float heightMetres)
        {
            return new CameraView(new Vector3(0f, heightMetres, 0f), Down, new[]
            {
                Vector3.Normalize(new Vector3(-1f, -1f, -1f)),
                Vector3.Normalize(new Vector3(1f, -1f, -1f)),
                Vector3.Normalize(new Vector3(-1f, -1f, 1f)),
                Vector3.Normalize(new Vector3(1f, -1f, 1f))
            });
        }

        [Test]
        public void FarthestDepth_LookingDown_IsTheHeightAboveTheGround()
        {
            Assert.AreEqual(60f, VisibleGround.FarthestDepth(LookingDown(60f), 0f), Tolerance);
            Assert.AreEqual(63f, VisibleGround.FarthestDepth(LookingDown(60f), -3f), Tolerance);
        }

        [Test]
        public void FarthestDepth_TiltedCamera_IsSetByTheTopCorners()
        {
            var forward = Vector3.Normalize(new Vector3(0f, -1f, 1f));
            var view = new CameraView(new Vector3(0f, 10f, 0f), forward, new[]
            {
                Vector3.Normalize(new Vector3(-0.2f, -1f, 0.5f)),
                Vector3.Normalize(new Vector3(0.2f, -1f, 0.5f)),
                Vector3.Normalize(new Vector3(-0.4f, -0.5f, 1f)),
                Vector3.Normalize(new Vector3(0.4f, -0.5f, 1f))
            });

            // The top corners reach the ground at (±8, 0, 20): depth along forward is (10 + 20) / √2.
            Assert.AreEqual(30f / (float)System.Math.Sqrt(2), VisibleGround.FarthestDepth(view, 0f), Tolerance);
        }

        [Test]
        public void FarthestDepth_CornerAtTheHorizon_IsInfinite()
        {
            var view = new CameraView(new Vector3(0f, 10f, 0f), Vector3.UnitZ, new[]
            {
                Vector3.Normalize(new Vector3(-1f, -1f, 1f)),
                Vector3.Normalize(new Vector3(1f, -1f, 1f)),
                Vector3.Normalize(new Vector3(-1f, 0f, 1f)),
                Vector3.Normalize(new Vector3(1f, 0.2f, 1f))
            });

            Assert.IsTrue(float.IsPositiveInfinity(VisibleGround.FarthestDepth(view, 0f)));
        }

        [Test]
        public void FarthestDepth_CameraBelowTheGround_IsInfinite()
        {
            Assert.IsTrue(float.IsPositiveInfinity(VisibleGround.FarthestDepth(LookingDown(-1f), 0f)));
        }
    }
}

using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class ShadowCascadesTests
    {
        private const float Tolerance = 0.001f;

        private static ShadowCascades Full()
        {
            return ShadowCascades.FromSplits(600f, 4, new[] { 0.05f, 0.15f, 0.3f });
        }

        [Test]
        public void FromSplits_TurnsFractionsIntoBounds()
        {
            ShadowCascades cascades = Full();

            Assert.AreEqual(4, cascades.Count);
            Assert.AreEqual(30f, cascades.FarBoundMetres(0), Tolerance);
            Assert.AreEqual(90f, cascades.FarBoundMetres(1), Tolerance);
            Assert.AreEqual(180f, cascades.FarBoundMetres(2), Tolerance);
            Assert.AreEqual(600f, cascades.DistanceMetres, Tolerance);
        }

        [Test]
        public void CoveringUpTo_KeepsEarlierBoundsAndEndsAtTheDepth()
        {
            ShadowCascades fitted = Full().CoveringUpTo(150f);

            Assert.AreEqual(3, fitted.Count);
            Assert.AreEqual(30f, fitted.FarBoundMetres(0), Tolerance);
            Assert.AreEqual(90f, fitted.FarBoundMetres(1), Tolerance);
            Assert.AreEqual(150f, fitted.DistanceMetres, Tolerance);
            Assert.AreEqual(0.2f, fitted.SplitFraction(0), Tolerance);
            Assert.AreEqual(0.6f, fitted.SplitFraction(1), Tolerance);
        }

        [Test]
        public void CoveringUpTo_ADepthOnABound_EndsThere()
        {
            ShadowCascades fitted = Full().CoveringUpTo(90f);

            Assert.AreEqual(2, fitted.Count);
            Assert.AreEqual(90f, fitted.DistanceMetres, Tolerance);
        }

        [Test]
        public void CoveringUpTo_InsideTheFirstCascade_LeavesOne()
        {
            ShadowCascades fitted = Full().CoveringUpTo(20f);

            Assert.AreEqual(1, fitted.Count);
            Assert.AreEqual(20f, fitted.DistanceMetres, Tolerance);
        }

        [Test]
        public void CoveringUpTo_BeyondTheDistance_KeepsTheCascades()
        {
            ShadowCascades full = Full();

            Assert.AreSame(full, full.CoveringUpTo(700f));
        }

        [Test]
        public void CoveringUpTo_NonPositiveDepth_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Full().CoveringUpTo(0f));
        }

        [TestCase(new float[0])]
        [TestCase(new[] { 10f, 5f })]
        [TestCase(new[] { 10f, 20f, 30f, 40f, 50f })]
        [TestCase(new[] { -1f })]
        public void Constructor_InvalidBounds_Throws(float[] bounds)
        {
            Assert.That(() => new ShadowCascades(bounds), Throws.InstanceOf<ArgumentException>());
        }
    }
}

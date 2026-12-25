using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class ShadowFitTests
    {
        private const float Tolerance = 0.001f;

        private static ShadowCascades Full()
        {
            return ShadowCascades.FromSplits(600f, 4, new[] { 0.05f, 0.15f, 0.3f });
        }

        [Test]
        public void LookingDown_EndsShadowsAtTheNextStepPastTheVisibleGround()
        {
            var fit = new ShadowFit(Full(), new ShadowFitSettings(true, 25f, 0f));

            ShadowCascades cascades = fit.CascadesFor(VisibleGroundTests.LookingDown(60f));

            Assert.AreEqual(75f, cascades.DistanceMetres, Tolerance);
            Assert.AreEqual(2, cascades.Count);
            Assert.AreEqual(30f, cascades.FarBoundMetres(0), Tolerance);
        }

        [Test]
        public void SameStep_ReturnsTheSameCascades()
        {
            var fit = new ShadowFit(Full(), new ShadowFitSettings(true, 25f, 0f));

            ShadowCascades first = fit.CascadesFor(VisibleGroundTests.LookingDown(60f));
            ShadowCascades second = fit.CascadesFor(VisibleGroundTests.LookingDown(62f));

            Assert.AreSame(first, second);
        }

        [Test]
        public void EndOfTheView_EndsTheShadowsToo()
        {
            var fit = new ShadowFit(Full(), new ShadowFitSettings(true, 25f, 0f));

            Assert.AreEqual(50f, fit.CascadesFor(VisibleGroundTests.LookingDown(60f), 40f).DistanceMetres, Tolerance);
        }

        [Test]
        public void LookingAtTheHorizon_KeepsTheFullCascades()
        {
            ShadowCascades full = Full();
            var fit = new ShadowFit(full, new ShadowFitSettings());
            var view = new CameraView(new Vector3(0f, 10f, 0f), Vector3.UnitZ, new[]
            {
                Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ
            });

            Assert.AreSame(full, fit.CascadesFor(view));
        }

        [Test]
        public void TurnedOff_KeepsTheFullCascades()
        {
            ShadowCascades full = Full();
            var fit = new ShadowFit(full, new ShadowFitSettings(false, 25f, 0f));

            Assert.AreSame(full, fit.CascadesFor(VisibleGroundTests.LookingDown(60f)));
        }

        [TestCase(0f, 0f)]
        [TestCase(-5f, 0f)]
        [TestCase(25f, float.NaN)]
        public void Settings_InvalidValues_Throw(float step, float lowestGround)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShadowFitSettings(true, step, lowestGround));
        }

        [Test]
        public void LowQuality_EndsShadowsSoonerInFewerCascades()
        {
            ShadowFitSettings settings = new ShadowFitSettings().WithLowQuality(2, 120f);

            ShadowCascades low = settings.CascadesOn(ShadowQuality.Low, Full());

            Assert.AreEqual(2, low.Count);
            Assert.AreEqual(30f, low.FarBoundMetres(0), Tolerance, "Shadows close by stay as sharp as they were.");
            Assert.AreEqual(120f, low.DistanceMetres, Tolerance);
        }

        [TestCase(ShadowQuality.Medium)]
        [TestCase(ShadowQuality.High)]
        public void HigherQualities_KeepTheFullCascades(ShadowQuality quality)
        {
            ShadowCascades full = Full();

            Assert.AreSame(full, new ShadowFitSettings().CascadesOn(quality, full));
        }

        [TestCase(0, 120f)]
        [TestCase(5, 120f)]
        [TestCase(2, 0f)]
        [TestCase(2, float.NaN)]
        public void Settings_InvalidLowQuality_Throw(int cascades, float distance)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShadowFitSettings().WithLowQuality(cascades, distance));
        }
    }
}
